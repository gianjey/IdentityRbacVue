# -*- coding: utf-8 -*-
"""Prove funzionali di IdentityRbacVue contro il sito in esecuzione e il suo database SQL Server.

Uso:
    python prova_rbac.py http://localhost:5992 "(localdb)\\MSSQLLocalDB" IdentityRbacVue

Le prove chiamano le API JSON come fa il client Vue (cookie di accesso piu' token anti-CSRF
nell'intestazione X-XSRF-TOKEN) e controllano il risultato direttamente nel database con sqlcmd.

L'utente amministratore e la sua password si passano con le variabili d'ambiente
RBAC_ADMIN_USER e RBAC_ADMIN_PW. Lo script crea e poi cancella i propri dati di prova
(privilegi, gruppi, utenti e articoli il cui nome inizia con "zz").
"""
import http.cookiejar
import json
import os
import re
import subprocess
import sys
import urllib.error
import urllib.parse
import urllib.request

BASE = sys.argv[1].rstrip("/") if len(sys.argv) > 1 else "http://localhost:5992"
SERVER = sys.argv[2] if len(sys.argv) > 2 else r"(localdb)\MSSQLLocalDB"
DATABASE = sys.argv[3] if len(sys.argv) > 3 else "IdentityRbacVue"
ADMIN_USER = os.environ.get("RBAC_ADMIN_USER", "")
ADMIN_PW = os.environ.get("RBAC_ADMIN_PW", "")
PW_PROVA = "Zz-Prova-" + "12345"
# Presente nella pagina del client compilato
CLIENT = '<div id="app">'

esiti = []


def verifica(nome, condizione, dettaglio=""):
    esiti.append((nome, bool(condizione)))
    print("%-4s %s%s" % ("ok" if condizione else "NO", nome,
                         "" if condizione or dettaglio == "" else "   [" + str(dettaglio)[:300] + "]"))


def sql(query):
    """Esegue una query e restituisce le righe come liste di stringhe."""
    out = subprocess.run(
        ["sqlcmd", "-S", SERVER, "-E", "-d", DATABASE, "-W", "-h", "-1", "-s", "|", "-I",
         "-Q", "SET NOCOUNT ON; " + query],
        capture_output=True, text=True).stdout
    # -I: le tabelle di Identity hanno indici filtrati, che richiedono QUOTED_IDENTIFIER attivo
    if re.search(r"^(Msg \d+, Level|Sqlcmd: Error)", out, re.M):
        raise RuntimeError("Errore SQL in: %s\n%s" % (query, out))
    return [r.split("|") for r in out.splitlines() if r.strip()]


def scalare(query):
    righe = sql(query)
    return righe[0][0] if righe else None


class Sessione:
    """Un browser: tiene i cookie e rimanda il token anti-CSRF come fa il client."""

    def __init__(self):
        self.jar = http.cookiejar.CookieJar()
        self.opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.jar))

    def _apri(self, req):
        try:
            r = self.opener.open(req, timeout=120)
            stato, testo, tipo = r.getcode(), r.read().decode("utf-8", "replace"), r.headers.get("Content-Type", "")
        except urllib.error.HTTPError as e:
            stato, testo, tipo = e.code, e.read().decode("utf-8", "replace"), e.headers.get("Content-Type", "")
        if "json" in tipo and testo:
            return stato, json.loads(testo)
        return stato, testo

    def get(self, percorso):
        return self._apri(urllib.request.Request(BASE + percorso))

    def me(self):
        """Chi e' l'utente collegato; la stessa chiamata consegna il token anti-CSRF."""
        return self.get("/api/account/me")[1]

    def invia(self, metodo, percorso, corpo=None, con_token=True):
        intestazioni = {"Content-Type": "application/json"}
        if con_token:
            token = next((c.value for c in self.jar if c.name == "XSRF-TOKEN"), None)
            if token is None:
                self.me()
                token = next((c.value for c in self.jar if c.name == "XSRF-TOKEN"), None)
            if token:
                intestazioni["X-XSRF-TOKEN"] = token
        dati = json.dumps(corpo if corpo is not None else {}).encode()
        return self._apri(urllib.request.Request(BASE + percorso, data=dati, headers=intestazioni, method=metodo))

    def post(self, percorso, corpo=None, con_token=True):
        return self.invia("POST", percorso, corpo, con_token)

    def put(self, percorso, corpo=None):
        return self.invia("PUT", percorso, corpo)

    def delete(self, percorso):
        return self.invia("DELETE", percorso)

    def login(self, utente, password):
        self.me()
        risposta = self.post("/api/account/login", {"email": utente, "password": password, "rememberMe": False})
        self.me()  # dopo l'accesso il token anti-CSRF cambia
        return risposta

    def autenticato(self):
        return self.me()["authenticated"]


def errori(corpo):
    return corpo.get("errors", []) if isinstance(corpo, dict) else []


def id_ruolo(nome):
    return scalare("SELECT Id FROM AspNetRoles WHERE Name='%s'" % nome)


def id_gruppo(nome):
    return scalare("SELECT Id FROM ApplicationGroups WHERE Name='%s'" % nome)


def id_utente(email):
    return scalare("SELECT Id FROM AspNetUsers WHERE Email='%s'" % email)


def ruoli_utente(email):
    return sorted(r[0] for r in sql(
        "SELECT r.Name FROM AspNetUserRoles ur JOIN AspNetRoles r ON r.Id=ur.RoleId "
        "JOIN AspNetUsers u ON u.Id=ur.UserId WHERE u.Email='%s'" % email))


def ruoli_gruppo(nome):
    return sorted(r[0] for r in sql(
        "SELECT r.Name FROM ApplicationGroupRoles gr JOIN AspNetRoles r ON r.Id=gr.ApplicationRoleId "
        "JOIN ApplicationGroups g ON g.Id=gr.ApplicationGroupId WHERE g.Name='%s'" % nome))


def orfani():
    return (int(scalare("SELECT COUNT(*) FROM ApplicationGroupRoles gr WHERE NOT EXISTS "
                        "(SELECT 1 FROM AspNetRoles r WHERE r.Id=gr.ApplicationRoleId)")),
            int(scalare("SELECT COUNT(*) FROM ApplicationUserGroups ug WHERE NOT EXISTS "
                        "(SELECT 1 FROM AspNetUsers u WHERE u.Id=ug.ApplicationUserId)")))


def pulizia():
    sql("DELETE FROM Articolo WHERE Titolo LIKE 'zz%';"
        "DELETE FROM AspNetUsers WHERE Email LIKE 'zz%';"
        "DELETE FROM ApplicationGroups WHERE Name LIKE 'zz%';"
        "DELETE FROM AspNetRoles WHERE Name LIKE 'zz%';")


def codice_del_link(link):
    return urllib.parse.parse_qs(urllib.parse.urlparse(link).query)


def main():
    if not ADMIN_USER or not ADMIN_PW:
        sys.exit("Impostare RBAC_ADMIN_USER e RBAC_ADMIN_PW")
    pulizia()
    orfani_iniziali = orfani()

    # ------------------------------------------------------ client Vue
    anonimo = Sessione()
    stato, corpo = anonimo.get("/")
    verifica("la pagina iniziale e' il client Vue", stato == 200 and CLIENT in corpo, stato)
    script = re.search(r'<script[^>]*src="/?([^"]+\.js)"', corpo if isinstance(corpo, str) else "")
    stile = re.search(r'<link[^>]*href="/?([^"]+\.css)"', corpo if isinstance(corpo, str) else "")
    verifica("script e stili del client vengono serviti", script is not None and stile is not None
             and anonimo.get("/" + script.group(1))[0] == 200 and "--bs-primary" in anonimo.get("/" + stile.group(1))[1])
    for pagina in ("/account/login", "/users/3/edit", "/articoli", "/una/pagina/qualsiasi"):
        stato, corpo = anonimo.get(pagina)
        verifica("l'indirizzo %s apre il client (le pagine le decide Vue)" % pagina, stato == 200 and CLIENT in corpo, stato)
    stato, corpo = anonimo.get("/api/inesistente")
    verifica("un indirizzo /api sconosciuto risponde 404, non il client", stato == 404 and CLIENT not in str(corpo), stato)

    # ---------------------------------------------------------------- anonimo
    io = anonimo.me()
    verifica("anonimo: nessun utente collegato, nessun privilegio", io["authenticated"] is False and io["roles"] == [], io)
    for api in ("/api/articoli", "/api/users", "/api/groups", "/api/roles", "/api/roles/all", "/api/groups/all", "/api/users/1"):
        stato, _ = anonimo.get(api)
        verifica("anonimo su %s: 401" % api, stato == 401, stato)
    stato, _ = anonimo.post("/api/roles", {"name": "zzPriv_Anonimo"})
    verifica("anonimo non puo' creare privilegi (401)", stato == 401 and id_ruolo("zzPriv_Anonimo") is None, stato)
    stato, _ = anonimo.post("/api/account/change-password", {"oldPassword": "a", "newPassword": "b", "confirmPassword": "b"})
    verifica("anonimo non puo' cambiare password (401)", stato == 401, stato)
    stato, corpo = anonimo.login(ADMIN_USER, "password-sbagliata-1A!")
    verifica("password sbagliata: accesso negato", stato == 400 and errori(corpo) and not anonimo.autenticato(), stato)
    senza_token = Sessione()
    stato, corpo = senza_token.post("/api/account/login", {"email": ADMIN_USER, "password": ADMIN_PW}, con_token=False)
    verifica("accesso senza token anti-CSRF rifiutato", stato == 400 and not senza_token.autenticato(), stato)

    # ---------------------------------------------------------- amministratore
    admin = Sessione()
    stato, _ = admin.login(ADMIN_USER, ADMIN_PW)
    io = admin.me()
    verifica("accesso amministratore", stato == 204 and io["authenticated"] and io["email"] == ADMIN_USER, (stato, io))
    verifica("l'amministratore vede i propri gruppi e privilegi", "Admin" in io["roles"] and "SuperAdmins" in io["groups"], io)
    cookie = [c for c in admin.jar if c.name == ".AspNetCore.Identity.Application"]
    verifica("il cookie di accesso non e' leggibile da JavaScript (HttpOnly)",
             len(cookie) == 1 and cookie[0].has_nonstandard_attr("httponly"), [c.name for c in admin.jar])
    for api in ("/api/roles", "/api/users", "/api/groups", "/api/articoli",
                "/api/roles?sort=name_desc&search=Art", "/api/users?sort=surname&page=1",
                "/api/groups?sort=description_desc&search=User", "/api/articoli?sort=titolo_desc",
                "/api/roles?page=2", "/api/users?page=99", "/api/roles/all", "/api/groups/all"):
        stato, _ = admin.get(api)
        verifica("amministratore legge %s" % api, stato == 200, stato)
    _, pagina = admin.get("/api/roles?sort=name_desc")
    nomi = [r["name"] for r in pagina["items"]]
    verifica("elenco ordinato e paginato dal server", nomi == sorted(nomi, reverse=True)
             and len(nomi) <= pagina["pageSize"] and pagina["total"] >= 5 and pagina["pageCount"] >= 1, pagina)
    _, pagina = admin.get("/api/roles?search=Articolo_")
    verifica("ricerca nell'elenco", pagina["total"] == 4 and all("Articolo_" in r["name"] for r in pagina["items"]), pagina)
    _, pagina = admin.get("/api/users?page=99")
    verifica("pagina oltre l'ultima: viene data l'ultima", pagina["page"] == pagina["pageCount"], pagina)

    # ------------------------------------------------------------- privilegi
    for nome in ("zzPriv_A", "zzPriv_B", "zzPriv_C"):
        stato, corpo = admin.post("/api/roles", {"name": nome})
        verifica("creazione privilegio %s" % nome, stato == 201 and id_ruolo(nome) == str(corpo["id"]), (stato, corpo))
    stato, corpo = admin.post("/api/roles", {"name": "zzPriv_A"})
    verifica("privilegio doppio: 400 con il messaggio", stato == 400 and any("zzPriv_A" in e for e in errori(corpo)) and
             int(scalare("SELECT COUNT(*) FROM AspNetRoles WHERE Name='zzPriv_A'")) == 1, (stato, corpo))
    stato, corpo = admin.post("/api/roles", {"name": ""})
    verifica("privilegio senza nome rifiutato", stato == 400 and errori(corpo) and
             int(scalare("SELECT COUNT(*) FROM AspNetRoles WHERE Name IS NULL OR Name=''")) == 0, stato)
    stato, _ = admin.post("/api/roles", {"name": "zzPriv_CSRF"}, con_token=False)
    verifica("creazione privilegio senza token anti-CSRF rifiutata", stato == 400 and id_ruolo("zzPriv_CSRF") is None, stato)
    stato, _ = admin.get("/api/roles/999999")
    verifica("dettaglio di un privilegio inesistente: 404", stato == 404, stato)
    stato, _ = admin.put("/api/roles/999999", {"name": "zzX"})
    verifica("salvataggio di un privilegio inesistente: 404", stato == 404 and id_ruolo("zzX") is None, stato)
    idc = id_ruolo("zzPriv_C")
    stato, corpo = admin.put("/api/roles/" + idc, {"name": "zzPriv_A"})
    verifica("rinomina su un nome gia' usato: 400", stato == 400 and errori(corpo) and
             scalare("SELECT Name FROM AspNetRoles WHERE Id=" + idc) == "zzPriv_C", stato)
    stato, _ = admin.put("/api/roles/" + idc, {"name": "zzPriv_C2"})
    verifica("rinomina privilegio", stato == 200 and scalare("SELECT Name FROM AspNetRoles WHERE Id=" + idc) == "zzPriv_C2", stato)
    stato, corpo = admin.get("/api/roles/" + idc)
    verifica("dettaglio privilegio", stato == 200 and corpo["name"] == "zzPriv_C2" and corpo["users"] == [], (stato, corpo))

    # ----------------------------------------------------------------- gruppi
    stato, corpo = admin.post("/api/groups", {"name": "zzGruppo1", "description": "prova 1",
                                              "roles": ["zzPriv_A", "Articolo_Read", "Articolo_Create"]})
    verifica("creazione gruppo con privilegi", stato == 201 and
             ruoli_gruppo("zzGruppo1") == ["Articolo_Create", "Articolo_Read", "zzPriv_A"], (stato, ruoli_gruppo("zzGruppo1")))
    stato, _ = admin.post("/api/groups", {"name": "zzGruppo2", "description": "prova 2", "roles": ["zzPriv_B", "Articolo_Read"]})
    verifica("creazione secondo gruppo", ruoli_gruppo("zzGruppo2") == ["Articolo_Read", "zzPriv_B"], stato)
    prima = int(scalare("SELECT COUNT(*) FROM ApplicationGroups"))
    for corpo_gruppo, caso in (({"name": "", "description": "senza nome"}, "senza nome"),
                               ({"description": "senza nome"}, "senza il campo nome"),
                               ({"name": "zzGruppo1", "description": "doppione"}, "con nome gia' usato")):
        stato, corpo = admin.post("/api/groups", corpo_gruppo)
        verifica("gruppo %s rifiutato" % caso, stato == 400 and errori(corpo) and
                 int(scalare("SELECT COUNT(*) FROM ApplicationGroups")) == prima, (stato, corpo))
    g1, g2 = id_gruppo("zzGruppo1"), id_gruppo("zzGruppo2")
    stato, corpo = admin.get("/api/groups/" + g1)
    verifica("dettaglio gruppo con privilegi e utenti", stato == 200 and sorted(corpo["roles"]) ==
             ["Articolo_Create", "Articolo_Read", "zzPriv_A"] and corpo["users"] == [], (stato, corpo))
    stato, _ = admin.get("/api/groups/999999")
    verifica("dettaglio di un gruppo inesistente: 404", stato == 404, stato)
    stato, _ = admin.put("/api/groups/999999", {"name": "zzFantasma"})
    verifica("modifica di un gruppo inesistente: 404", stato == 404 and id_gruppo("zzFantasma") is None, stato)
    stato, _ = admin.delete("/api/groups/999999")
    verifica("cancellazione di un gruppo inesistente: 404", stato == 404, stato)
    stato, corpo = admin.put("/api/groups/" + g1, {"name": "", "description": "x"})
    verifica("modifica gruppo senza nome: 400, nulla cambia", stato == 400 and
             scalare("SELECT Name FROM ApplicationGroups WHERE Id=" + g1) == "zzGruppo1" and len(ruoli_gruppo("zzGruppo1")) == 3, stato)
    stato, _ = admin.post("/api/groups", {"name": "zzGruppo3", "roles": ["zzNonEsiste", "Articolo_Read"]})
    verifica("i privilegi inesistenti indicati per un gruppo vengono ignorati", ruoli_gruppo("zzGruppo3") == ["Articolo_Read"], stato)

    # ----------------------------------------------------------------- utenti
    def crea_utente(email, gruppi, password=PW_PROVA, con_token=True):
        return admin.post("/api/users", {"email": email, "name": "Nome", "surName": "Cognome", "password": password,
                                         "confirmPassword": password, "groupIds": [int(g) for g in gruppi]}, con_token=con_token)

    stato, corpo = crea_utente("zz1@prova.test", [g1])
    verifica("creazione utente nel gruppo 1", stato == 201 and id_utente("zz1@prova.test") == str(corpo["id"]), stato)
    verifica("l'utente riceve i privilegi del gruppo",
             ruoli_utente("zz1@prova.test") == ["Articolo_Create", "Articolo_Read", "zzPriv_A"], ruoli_utente("zz1@prova.test"))
    stato, _ = crea_utente("zz2@prova.test", [g1, g2])
    verifica("utente in due gruppi: unione dei privilegi",
             ruoli_utente("zz2@prova.test") == ["Articolo_Create", "Articolo_Read", "zzPriv_A", "zzPriv_B"],
             (stato, ruoli_utente("zz2@prova.test")))
    stato, _ = crea_utente("zz3@prova.test", [])
    verifica("utente senza gruppi: nessun privilegio",
             id_utente("zz3@prova.test") is not None and ruoli_utente("zz3@prova.test") == [], stato)
    stato, corpo = crea_utente("zz4@prova.test", [g1], password="debole")
    verifica("password debole: 400 con i messaggi", stato == 400 and len(errori(corpo)) >= 1 and id_utente("zz4@prova.test") is None, stato)
    stato, corpo = admin.post("/api/users", {"email": "zz4@prova.test", "password": PW_PROVA, "confirmPassword": PW_PROVA + "x"})
    verifica("conferma della password diversa: 400", stato == 400 and errori(corpo) and id_utente("zz4@prova.test") is None, stato)
    stato, corpo = crea_utente("zz1@prova.test", [g1])
    verifica("email gia' usata: 400", stato == 400 and errori(corpo) and
             int(scalare("SELECT COUNT(*) FROM AspNetUsers WHERE Email='zz1@prova.test'")) == 1, stato)
    stato, _ = crea_utente("zzcsrf@prova.test", [g1], con_token=False)
    verifica("creazione utente senza token anti-CSRF rifiutata", stato == 400 and id_utente("zzcsrf@prova.test") is None, stato)
    stato, _ = crea_utente("zz5@prova.test", [999999, g2])
    verifica("i gruppi inesistenti indicati per un utente vengono ignorati",
             ruoli_utente("zz5@prova.test") == ["Articolo_Read", "zzPriv_B"], (stato, ruoli_utente("zz5@prova.test")))
    u1, u2, u3 = id_utente("zz1@prova.test"), id_utente("zz2@prova.test"), id_utente("zz3@prova.test")
    stato, corpo = admin.get("/api/users/" + u2)
    verifica("dettaglio utente con i suoi gruppi", stato == 200 and corpo["email"] == "zz2@prova.test"
             and sorted(g["name"] for g in corpo["groups"]) == ["zzGruppo1", "zzGruppo2"], (stato, corpo))
    verifica("le risposte sugli utenti non contengono l'hash della password",
             "hash" not in json.dumps(corpo).lower() and "stamp" not in json.dumps(admin.get("/api/users")[1]).lower())
    stato, _ = admin.get("/api/users/999999")
    verifica("dettaglio di un utente inesistente: 404", stato == 404, stato)
    stato, _ = admin.put("/api/users/999999", {"email": "zzfantasma@prova.test"})
    verifica("modifica di un utente inesistente: 404", stato == 404 and id_utente("zzfantasma@prova.test") is None, stato)
    stato, corpo = admin.put("/api/users/" + u3, {"email": "non-una-email", "name": "N", "surName": "C"})
    verifica("modifica utente con email non valida: 400", stato == 400 and
             scalare("SELECT Email FROM AspNetUsers WHERE Id=" + u3) == "zz3@prova.test", stato)
    stato, corpo = admin.put("/api/users/" + u3, {"email": "zz1@prova.test", "name": "N", "surName": "C", "groupIds": [int(g2)]})
    verifica("modifica utente con email di un altro: 400, ne' dati ne' gruppi cambiano", stato == 400 and errori(corpo) and
             scalare("SELECT Email FROM AspNetUsers WHERE Id=" + u3) == "zz3@prova.test" and ruoli_utente("zz3@prova.test") == [], stato)
    stato, _ = admin.put("/api/users/" + u3, {"email": "zz3@prova.test", "name": "Nuovo", "surName": "Nome", "groupIds": [int(g2)]})
    verifica("modifica utente: dati e gruppi salvati", stato == 200 and scalare("SELECT Name FROM AspNetUsers WHERE Id=" + u3) == "Nuovo"
             and ruoli_utente("zz3@prova.test") == ["Articolo_Read", "zzPriv_B"], (stato, ruoli_utente("zz3@prova.test")))
    stato, corpo = admin.get("/api/roles/" + id_ruolo("zzPriv_A"))
    verifica("il dettaglio del privilegio elenca gli utenti che lo hanno",
             sorted(u["email"] for u in corpo["users"]) == ["zz1@prova.test", "zz2@prova.test"], corpo)

    # ------------------------------------------- controllo degli accessi (403)
    utente1 = Sessione()
    utente1.login("zz1@prova.test", PW_PROVA)
    io = utente1.me()
    verifica("accesso dell'utente 1", io["authenticated"] and io["email"] == "zz1@prova.test")
    verifica("l'utente 1 riceve l'elenco dei propri privilegi (serve al menu)",
             io["roles"] == ["Articolo_Create", "Articolo_Read", "zzPriv_A"] and io["groups"] == ["zzGruppo1"], io)
    if scalare("SELECT COUNT(*) FROM Articolo") == "0":
        sql("INSERT INTO Articolo (Titolo, Testo) VALUES ('zzBase', 'articolo di prova')")
    art = scalare("SELECT MIN(id) FROM Articolo")
    for api, atteso in (("/api/articoli", 200), ("/api/articoli/" + art, 200), ("/api/users", 403), ("/api/groups", 403),
                        ("/api/roles", 403), ("/api/users/" + u1, 403), ("/api/roles/all", 403), ("/api/groups/all", 403)):
        stato, _ = utente1.get(api)
        verifica("utente 1 legge %s: %d" % (api, atteso), stato == atteso, stato)
    stato, corpo = utente1.post("/api/articoli", {"titolo": "zzArticolo", "testo": "testo di prova"})
    verifica("utente 1 crea un articolo", stato == 201 and scalare("SELECT COUNT(*) FROM Articolo WHERE Titolo='zzArticolo'") == "1", stato)
    zz = scalare("SELECT id FROM Articolo WHERE Titolo='zzArticolo'")
    quanti = scalare("SELECT COUNT(*) FROM Articolo")
    for titolo, testo, caso in (("", "testo", "senza titolo"), ("zzTitolo", "", "senza testo"),
                                ("zz" + "t" * 60, "testo", "con titolo troppo lungo"), ("zzTitolo", "t" * 300, "con testo troppo lungo")):
        stato, corpo = utente1.post("/api/articoli", {"titolo": titolo, "testo": testo})
        verifica("articolo %s: 400 con il messaggio" % caso, stato == 400 and errori(corpo)
                 and scalare("SELECT COUNT(*) FROM Articolo") == quanti, (stato, corpo))
    stato, _ = utente1.post("/api/articoli", {"titolo": "zzSenzaToken", "testo": "x"}, con_token=False)
    verifica("creazione articolo senza token anti-CSRF rifiutata", stato == 400 and scalare("SELECT COUNT(*) FROM Articolo") == quanti, stato)
    stato, _ = utente1.delete("/api/articoli/" + zz)
    verifica("utente 1 non puo' cancellare l'articolo (403)", stato == 403 and
             scalare("SELECT COUNT(*) FROM Articolo WHERE id=" + zz) == "1", stato)
    stato, _ = utente1.put("/api/articoli/" + zz, {"titolo": "zzModificato", "testo": "x"})
    verifica("utente 1 non puo' modificare l'articolo (403)", stato == 403 and
             scalare("SELECT Titolo FROM Articolo WHERE id=" + zz) == "zzArticolo", stato)
    stato, _ = utente1.post("/api/roles", {"name": "zzPriv_Abuso"})
    verifica("utente 1 non puo' creare privilegi (403)", stato == 403 and id_ruolo("zzPriv_Abuso") is None, stato)
    stato, _ = utente1.put("/api/users/" + u1, {"email": "zz1@prova.test", "groupIds": [int(scalare("SELECT Id FROM ApplicationGroups WHERE Name='SuperAdmins'"))]})
    verifica("utente 1 non puo' mettersi nel gruppo degli amministratori (403)", stato == 403
             and "Admin" not in ruoli_utente("zz1@prova.test"), stato)
    stato, _ = utente1.delete("/api/users/" + u3)
    verifica("utente 1 non puo' cancellare utenti (403)", stato == 403 and id_utente("zz3@prova.test") is not None, stato)

    senza = Sessione()
    senza.login("zz3@prova.test", PW_PROVA)
    # l'utente 3 ha solo Articolo_Read e zzPriv_B
    stato, _ = senza.get("/api/articoli")
    verifica("utente 3 legge gli articoli", stato == 200, stato)
    stato, _ = senza.post("/api/articoli", {"titolo": "zzNo", "testo": "x"})
    verifica("utente 3 non puo' creare articoli (403)", stato == 403 and scalare("SELECT COUNT(*) FROM Articolo") == quanti, stato)
    stato, _ = admin.post("/api/articoli", {"titolo": "zzAdmin", "testo": "x"})
    verifica("l'amministratore legge gli articoli ma non li crea (403)", stato == 403, stato)

    # ------------------------------------- cambio dei privilegi di un gruppo
    stato, _ = admin.put("/api/groups/" + g1, {"name": "zzGruppo1", "description": "modificato",
                                               "roles": ["Articolo_Read", "Articolo_Edit", "Articolo_Delete"]})
    verifica("modifica dei privilegi del gruppo 1", stato == 200 and
             ruoli_gruppo("zzGruppo1") == ["Articolo_Delete", "Articolo_Edit", "Articolo_Read"], (stato, ruoli_gruppo("zzGruppo1")))
    verifica("i privilegi dell'utente 1 seguono il gruppo",
             ruoli_utente("zz1@prova.test") == ["Articolo_Delete", "Articolo_Edit", "Articolo_Read"], ruoli_utente("zz1@prova.test"))
    verifica("utente 2: privilegi del gruppo 1 nuovi piu' quelli del gruppo 2",
             ruoli_utente("zz2@prova.test") == ["Articolo_Delete", "Articolo_Edit", "Articolo_Read", "zzPriv_B"],
             ruoli_utente("zz2@prova.test"))
    stato, _ = utente1.post("/api/articoli", {"titolo": "zzDopo", "testo": "x"})
    verifica("privilegio tolto: la sessione gia' aperta lo perde subito (403)", stato == 403, stato)
    verifica("la sessione gia' aperta vede i nuovi privilegi",
             utente1.me()["roles"] == ["Articolo_Delete", "Articolo_Edit", "Articolo_Read"], utente1.me()["roles"])
    stato, _ = utente1.put("/api/articoli/" + zz, {"titolo": "zzModificato", "testo": "y"})
    verifica("privilegio aggiunto: la sessione gia' aperta lo ottiene subito",
             stato == 200 and scalare("SELECT Titolo FROM Articolo WHERE id=" + zz) == "zzModificato", stato)
    stato, _ = utente1.put("/api/articoli/999999", {"titolo": "zzFantasma", "testo": "y"})
    verifica("modifica di un articolo inesistente: 404", stato == 404, stato)
    stato, _ = utente1.get("/api/articoli/999999")
    verifica("dettaglio di un articolo inesistente: 404", stato == 404, stato)
    stato, _ = utente1.delete("/api/articoli/999999")
    verifica("cancellazione di un articolo inesistente: 404", stato == 404, stato)
    stato, _ = utente1.delete("/api/articoli/" + zz)
    verifica("utente 1 ora cancella l'articolo", stato == 204 and scalare("SELECT COUNT(*) FROM Articolo WHERE id=" + zz) == "0", stato)

    # --------------------------------------------- cambio dei gruppi dell'utente
    dati2 = {"email": "zz2@prova.test", "name": "Nome", "surName": "Cognome"}
    stato, _ = admin.put("/api/users/" + u2, dict(dati2, groupIds=[int(g2)]))
    verifica("utente 2 tolto dal gruppo 1: restano i privilegi del gruppo 2",
             ruoli_utente("zz2@prova.test") == ["Articolo_Read", "zzPriv_B"], (stato, ruoli_utente("zz2@prova.test")))
    stato, _ = admin.put("/api/users/" + u2, dati2)
    verifica("utente 2 tolto da tutti i gruppi: nessun privilegio", ruoli_utente("zz2@prova.test") == [], stato)
    admin.put("/api/users/" + u2, dict(dati2, groupIds=[int(g1), int(g2)]))

    # --------------------------------------------------------- cancellazioni
    idb = id_ruolo("zzPriv_B")
    stato, _ = admin.delete("/api/roles/" + idb)
    verifica("cancellazione di un privilegio in uso", stato == 204 and id_ruolo("zzPriv_B") is None, stato)
    verifica("il privilegio cancellato sparisce da gruppi e utenti, senza righe orfane",
             orfani() == orfani_iniziali and "zzPriv_B" not in ruoli_utente("zz2@prova.test")
             and ruoli_gruppo("zzGruppo2") == ["Articolo_Read"], (orfani(), ruoli_gruppo("zzGruppo2")))
    stato, corpo = admin.get("/api/groups/" + g2)
    verifica("il gruppo resta leggibile dopo la cancellazione del privilegio", stato == 200 and corpo["roles"] == ["Articolo_Read"], stato)
    stato, _ = admin.delete("/api/roles/999999")
    verifica("cancellazione di un privilegio inesistente: 404", stato == 404, stato)

    stato, _ = admin.delete("/api/groups/" + g1)
    verifica("cancellazione del gruppo 1", stato == 204 and id_gruppo("zzGruppo1") is None, stato)
    verifica("gli utenti del gruppo cancellato perdono i suoi privilegi",
             ruoli_utente("zz1@prova.test") == [] and ruoli_utente("zz2@prova.test") == ["Articolo_Read"],
             (ruoli_utente("zz1@prova.test"), ruoli_utente("zz2@prova.test")))
    stato, _ = utente1.get("/api/articoli")
    verifica("utente 1 rimasto senza privilegi: 403 sugli articoli", stato == 403, stato)

    altra = Sessione()
    altra.login("zz2@prova.test", PW_PROVA)
    stato, _ = admin.delete("/api/users/" + u2)
    verifica("cancellazione dell'utente 2", stato == 204 and id_utente("zz2@prova.test") is None, stato)
    verifica("nessuna riga orfana dopo la cancellazione dell'utente",
             orfani() == orfani_iniziali and scalare("SELECT COUNT(*) FROM ApplicationUserGroups WHERE ApplicationUserId=" + u2) == "0"
             and scalare("SELECT COUNT(*) FROM AspNetUserRoles WHERE UserId=" + u2) == "0", orfani())
    verifica("la sessione aperta dell'utente cancellato viene chiusa", not altra.autenticato() and altra.get("/api/articoli")[0] == 401)
    stato, _ = admin.delete("/api/users/999999")
    verifica("cancellazione di un utente inesistente: 404", stato == 404, stato)
    senza2 = Sessione()
    senza2.login("zz2@prova.test", PW_PROVA)
    verifica("l'utente cancellato non accede piu'", not senza2.autenticato())

    # ------------------------------------- registrazione, password dimenticata, cambio password
    nuovo = Sessione()
    registrazione = {"email": "zzreg@prova.test", "name": "Reg", "surName": "Istrato", "password": PW_PROVA,
                     "confirmPassword": PW_PROVA, "groupIds": [int(scalare("SELECT Id FROM ApplicationGroups WHERE Name='SuperAdmins'"))]}
    stato, corpo = nuovo.post("/api/account/register", registrazione)
    link = corpo.get("link") if isinstance(corpo, dict) else None
    verifica("registrazione: utente creato, email non confermata, link restituito in locale", stato == 200 and link
             and "/account/confirm-email?" in link and scalare("SELECT EmailConfirmed FROM AspNetUsers WHERE Email='zzreg@prova.test'") == "0", (stato, corpo))
    verifica("chi si registra non puo' scegliersi i gruppi: nessun privilegio", ruoli_utente("zzreg@prova.test") == [])
    if link:
        stato, corpo = nuovo.get(link.replace(BASE, ""))
        verifica("il link di conferma apre una pagina del client", stato == 200 and CLIENT in corpo, stato)
        parametri = codice_del_link(link)
        stato, _ = nuovo.post("/api/account/confirm-email", {"userId": int(parametri["userId"][0]), "code": "codice-falso"})
        verifica("conferma dell'email con codice falso rifiutata", stato == 400 and
                 scalare("SELECT EmailConfirmed FROM AspNetUsers WHERE Email='zzreg@prova.test'") == "0", stato)
        stato, _ = nuovo.post("/api/account/confirm-email", {"userId": int(parametri["userId"][0]), "code": parametri["code"][0]})
        verifica("conferma dell'email", stato == 204 and
                 scalare("SELECT EmailConfirmed FROM AspNetUsers WHERE Email='zzreg@prova.test'") == "1", stato)
    stato, corpo = nuovo.post("/api/account/register", registrazione)
    verifica("registrazione con email gia' usata rifiutata", stato == 400 and errori(corpo) and
             scalare("SELECT COUNT(*) FROM AspNetUsers WHERE Email='zzreg@prova.test'") == "1", stato)
    stato, corpo = nuovo.post("/api/account/forgot-password", {"email": "zzinesistente@prova.test"})
    verifica("password dimenticata per un utente inesistente: stessa risposta, nessun link", stato == 200 and corpo == {"link": None}, (stato, corpo))
    stato, corpo = nuovo.post("/api/account/forgot-password", {"email": "zz1@prova.test"})
    verifica("password dimenticata per un'email non confermata: nessun link", stato == 200 and corpo == {"link": None}, (stato, corpo))
    stato, corpo = nuovo.post("/api/account/forgot-password", {"email": "zzreg@prova.test"})
    link = corpo.get("link") if isinstance(corpo, dict) else None
    verifica("password dimenticata: link restituito in locale", stato == 200 and link and "/account/reset-password?code=" in link, (stato, corpo))
    pw_nuova = PW_PROVA + "-b"
    if link:
        codice = codice_del_link(link)["code"][0]
        cambio = {"email": "zzreg@prova.test", "password": pw_nuova, "confirmPassword": pw_nuova}
        stato, corpo = nuovo.post("/api/account/reset-password", dict(cambio, code="codice-falso"))
        verifica("cambio password con codice falso rifiutato", stato == 400 and errori(corpo), stato)
        stato, corpo = nuovo.post("/api/account/reset-password", dict(cambio, email="zz1@prova.test", code=codice))
        verifica("il codice di un utente non vale per un altro", stato == 400 and errori(corpo), stato)
        stato, _ = nuovo.post("/api/account/reset-password", dict(cambio, code=codice))
        verifica("cambio password con il codice giusto", stato == 204, stato)
    vecchia = Sessione()
    vecchia.login("zzreg@prova.test", PW_PROVA)
    verifica("la vecchia password non vale piu'", not vecchia.autenticato())
    a1, a2 = Sessione(), Sessione()
    a1.login("zzreg@prova.test", pw_nuova)
    a2.login("zzreg@prova.test", pw_nuova)
    verifica("accesso con la nuova password (due sessioni)", a1.autenticato() and a2.autenticato())
    pw_terza = PW_PROVA + "-c"
    stato, corpo = a1.post("/api/account/change-password", {"oldPassword": "sbagliata-1A!", "newPassword": pw_terza, "confirmPassword": pw_terza})
    verifica("cambio password con la password attuale sbagliata: 400", stato == 400 and errori(corpo), stato)
    stato, _ = a1.post("/api/account/change-password", {"oldPassword": pw_nuova, "newPassword": pw_terza, "confirmPassword": pw_terza})
    verifica("cambio password dal profilo", stato == 204, stato)
    verifica("chi ha cambiato la password resta collegato", a1.autenticato())
    verifica("l'altra sessione dello stesso utente viene chiusa", not a2.autenticato())
    stato, corpo = admin.post("/api/account/forgot-password", {"email": "zz1@prova.test"})
    verifica("l'amministratore ottiene il link di cambio password anche per un'email non confermata",
             stato == 200 and corpo.get("link") and scalare("SELECT EmailConfirmed FROM AspNetUsers WHERE Email='zz1@prova.test'") == "1", (stato, corpo))

    # ------------------------------------------------- blocco dopo cinque password sbagliate
    for _ in range(5):
        Sessione().login("zzreg@prova.test", "sbagliata-1A!")
    bloccato = Sessione()
    stato, corpo = bloccato.login("zzreg@prova.test", pw_terza)
    verifica("dopo 5 password sbagliate l'utente e' bloccato anche con quella giusta (423)",
             stato == 423 and not bloccato.autenticato() and "Locked out" in errori(corpo)[0], (stato, corpo))
    sql("UPDATE AspNetUsers SET LockoutEnd=NULL, AccessFailedCount=0 WHERE Email='zzreg@prova.test'")
    verifica("finito il blocco l'utente rientra", bloccato.login("zzreg@prova.test", pw_terza)[0] == 204 and bloccato.autenticato())
    for _ in range(6):
        Sessione().login(ADMIN_USER, "sbagliata-1A!")
    verifica("l'amministratore iniziale (blocco disattivato) non viene bloccato", admin.get("/api/users")[0] == 200
             and Sessione().login(ADMIN_USER, ADMIN_PW)[0] == 204
             and scalare("SELECT LockoutEnabled FROM AspNetUsers WHERE Email='%s'" % ADMIN_USER) == "0")

    # ------------------------------------------------- protezione dell'ultimo amministratore
    ida = id_ruolo("Admin")
    stato, corpo = admin.delete("/api/roles/" + ida)
    verifica("il privilegio Admin non si puo' cancellare", stato == 400 and errori(corpo) and id_ruolo("Admin") is not None, stato)
    stato, corpo = admin.put("/api/roles/" + ida, {"name": "zzAdminRinominato"})
    verifica("il privilegio Admin non si puo' rinominare", stato == 400 and errori(corpo) and id_ruolo("Admin") is not None, stato)
    me = id_utente(ADMIN_USER)

    # Nessuna operazione puo' lasciare l'applicazione senza un utente con il privilegio Admin
    gruppi_admin = sql("SELECT g.Id, g.Name, g.Description FROM ApplicationGroups g JOIN ApplicationGroupRoles gr "
                       "ON gr.ApplicationGroupId=g.Id JOIN AspNetRoles r ON r.Id=gr.ApplicationRoleId WHERE r.Name='Admin'")
    altri_admin = scalare("SELECT COUNT(*) FROM AspNetUserRoles ur JOIN AspNetRoles r ON r.Id=ur.RoleId "
                          "WHERE r.Name='Admin' AND ur.UserId<>" + me)
    if len(gruppi_admin) == 1 and altri_admin == "0":
        ga, nome_ga, descr_ga = gruppi_admin[0]
        stato, corpo = admin.put("/api/groups/" + ga, {"name": nome_ga, "description": descr_ga, "roles": []})
        verifica("togliere Admin dall'unico gruppo che lo concede: rifiutato", stato == 400 and errori(corpo)
                 and ruoli_gruppo(nome_ga) == ["Admin"] and "Admin" in ruoli_utente(ADMIN_USER), (stato, ruoli_gruppo(nome_ga)))
        stato, corpo = admin.put("/api/users/" + me, {"email": ADMIN_USER, "name": "zzCambiato", "surName": "x", "groupIds": []})
        verifica("togliere l'ultimo amministratore dai gruppi: rifiutato, dati invariati", stato == 400 and errori(corpo)
                 and "Admin" in ruoli_utente(ADMIN_USER) and scalare("SELECT Name FROM AspNetUsers WHERE Id=" + me) != "zzCambiato", stato)
        stato, corpo = admin.delete("/api/groups/" + ga)
        verifica("cancellare l'unico gruppo che concede Admin: rifiutato", stato == 400 and errori(corpo) and
                 id_gruppo(nome_ga) is not None and "Admin" in ruoli_utente(ADMIN_USER), stato)
        stato, _ = admin.put("/api/groups/" + ga, {"name": nome_ga, "description": descr_ga, "roles": ["Admin", "Articolo_Read"]})
        verifica("aggiungere un privilegio al gruppo degli amministratori resta possibile",
                 ruoli_gruppo(nome_ga) == ["Admin", "Articolo_Read"], (stato, ruoli_gruppo(nome_ga)))
        admin.put("/api/groups/" + ga, {"name": nome_ga, "description": descr_ga, "roles": ["Admin"]})
        verifica("gruppo degli amministratori riportato com'era", ruoli_gruppo(nome_ga) == ["Admin"])
    stato, corpo = admin.delete("/api/users/" + me)
    verifica("l'amministratore non puo' cancellare se stesso", stato == 400 and errori(corpo) and id_utente(ADMIN_USER) is not None, stato)
    stato, _ = admin.get("/api/users")
    verifica("l'amministratore lavora ancora dopo i tentativi", stato == 200, stato)

    # ------------------------------------------------------------------ uscita
    stato, _ = admin.post("/api/account/logout")
    verifica("uscita dell'amministratore", stato == 204 and not admin.autenticato() and admin.get("/api/users")[0] == 401, stato)

    pulizia()
    rimasti = scalare("SELECT (SELECT COUNT(*) FROM AspNetUsers WHERE Email LIKE 'zz%') + (SELECT COUNT(*) FROM AspNetRoles "
                      "WHERE Name LIKE 'zz%') + (SELECT COUNT(*) FROM ApplicationGroups WHERE Name LIKE 'zz%') + "
                      "(SELECT COUNT(*) FROM Articolo WHERE Titolo LIKE 'zz%')")
    verifica("dati di prova rimossi, nessuna riga orfana", orfani() == orfani_iniziali and rimasti == "0", (orfani(), rimasti))

    falliti = [n for n, ok in esiti if not ok]
    print("\n%d prove, %d fallite" % (len(esiti), len(falliti)))
    for n in falliti:
        print("  NO  " + n)
    sys.exit(1 if falliti else 0)


if __name__ == "__main__":
    main()
