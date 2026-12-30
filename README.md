# IdentityRbacVue

**English** | [Italiano](README.it.md)

A base for applications with role-based access control (RBAC), split in two parts:

- **`Api`**: JSON API in ASP.NET Core on .NET 10, without MVC (minimal API), with ASP.NET Core Identity and Entity Framework Core on SQL Server;
- **`ClientApp`**: interface in Vue 3.5 (Vite 8, Vue Router 5) with Bootstrap 5.3.9.

It is the Vue-client version of [IdentityRbacCore](https://github.com/gianjey/IdentityRbacCore) (ASP.NET Core MVC), which in turn derives from [Identity2Rbac](https://github.com/gianjey/Identity2Rbac) (ASP.NET MVC 5). The same project exists with a client in [Angular](https://github.com/gianjey/IdentityRbacAngular) and [React](https://github.com/gianjey/IdentityRbacReact): the API is identical, only `ClientApp` changes.

The application has the pages to sign in and register, the user profile, the administration pages for privileges, groups and users, and an example table (`Articolo`, "article") whose operations are protected by privileges. The repository also contains a script that tests the API of the running site and the unit tests of the client.

A user belongs to one or more **roles** (called *groups* here); each role collects **privileges**; each API call declares which privilege is needed to run it.

![Home page](docs/img/home.png)

The heart of the project is the page where the privileges granted by a group are chosen:

![Editing a group: choosing the privileges the group grants](docs/img/gruppo-modifica.png)

## The versions of this project

The same application exists in five repositories.

| Repository | Server | Interface |
| --- | --- | --- |
| [Identity2Rbac](https://github.com/gianjey/Identity2Rbac) | ASP.NET MVC 5, .NET Framework 4.8 | Razor views, Bootstrap 3 |
| [IdentityRbacCore](https://github.com/gianjey/IdentityRbacCore) | ASP.NET Core MVC, .NET 10 | Razor views, Bootstrap 5 |
| [IdentityRbacAngular](https://github.com/gianjey/IdentityRbacAngular) | ASP.NET Core minimal API, .NET 10 | Angular client, Bootstrap 5 |
| [IdentityRbacReact](https://github.com/gianjey/IdentityRbacReact) | ASP.NET Core minimal API, .NET 10 | React client, Bootstrap 5 |
| **IdentityRbacVue** (this one) | ASP.NET Core minimal API, .NET 10 | Vue client, Bootstrap 5 |

## How things are named

Identity only knows users and "roles". The project uses Identity roles as privileges and adds the level of groups on top:

| Concept | In the code and in the database | Example |
| --- | --- | --- |
| Privilege | Identity role, table `AspNetRoles` | `Articolo_Edit` |
| Role | Group, table `ApplicationGroups` | `Redattori` (editors) |
| Privileges of a role | `ApplicationGroupRoles` | `Redattori` → `Articolo_Read`, `Articolo_Create`, `Articolo_Edit` |
| Roles of a user | `ApplicationUserGroups` | Mario → `Redattori` |
| Effective privileges of a user | `AspNetUserRoles`, computed by the program | Mario → the three privileges above |

The two link tables have a foreign key with cascade delete both towards the group and towards the privilege or the user: when one of these is deleted the database removes the links by itself.

## How it works

```mermaid
flowchart LR
    B[Browser<br>Vue client] -- "/api calls<br>sign-in cookie + anti-CSRF token" --> A[ASP.NET Core API<br>minimal API]
    A -- "JSON, or 401 / 403" --> B
    A --> I[ASP.NET Core Identity<br>ApplicationGroupManager]
    I --> D[(SQL Server)]
```

### On the server

1. The administrator creates the privileges, collects them in groups and assigns the groups to the users.
2. At every change `ApplicationGroupManager` recomputes the privileges of the user as the union of the privileges of all the user's groups. Privileges are never assigned directly to a user.
3. Each endpoint declares the required privilege with `RequireRoles`:

```csharp
var group = app.MapGroup("/api/articoli").RequireAuthorization();

group.MapGet("/", ...).RequireRoles("Admin", "Articolo_Read");   // one of the two privileges is enough
group.MapPut("/{id:int}", ...).RequireRoles("Articolo_Edit");
```

4. A caller who is not signed in gets **401**; a signed-in user without the privilege gets **403**.
5. At every request the signed-in user and their privileges are read again from the database. A removed privilege stops working at once, also for users who are already signed in; a user who was deleted or changed password is signed out of the other sessions. The interval is set with `Identity:RefreshSeconds` (0 = at every request, which costs a few more queries per call).

### Between client and server

- **Sign-in**: after login the server hands over an `HttpOnly` cookie, which JavaScript cannot read. No token is stored in the browser.
- **Who am I**: at start, and at every change to a protected page, the client calls `GET /api/account/me` and receives the signed-in user with their groups and privileges.
- **Anti-CSRF**: the same call hands over the `XSRF-TOKEN` cookie. `core/api.ts` sends its value back in the `X-XSRF-TOKEN` header of every call that changes something; without it, the API answers 400.
- **Errors**: refused operations answer 400 with `{ "errors": ["..."] }`, which the client shows above the form.

### In the client

The list of privileges only serves to decide what to show: the data stays protected by the server.

- The **menu** shows only the allowed entries (`auth.hasAny('Admin', 'Articolo_Read')`).
- The **routes** declare what they need in `meta` (`auth: true` or `roles: ['Admin']`) and a single check in `router.beforeEach` applies it: a visitor who is not signed in goes to the login page and then returns where they wanted to go, a user without the privilege sees the 403 page.
- `core/api.ts` notifies the application, which takes the user to login or to the 403 page also when it is an API call that answers 401 or 403, for example because the privilege has just been removed.

Here a user of the `Redattori` group: the user sees the articles, can create and edit them but not delete them, and does not have the administration entries.

![List of articles as an editor sees it](docs/img/articoli-redattore.png)

![Editing an article](docs/img/articolo-modifica.png)

If the user tries to open an administration page:

![403 page for a user without the privilege](docs/img/accesso-negato.png)

Each user sees in their profile the groups they belong to and the privileges that follow from them:

![User profile with groups and privileges](docs/img/profilo.png)

### Protecting a new feature

1. Choose the names of the privileges, for example `Fattura_Read` and `Fattura_Edit`, and put them in `RequireRoles(...)` on the endpoints.
2. In the client, use the same names in `meta: { roles: [...] }` on the routes (`router.ts`) and in `auth.hasAny(...)` for menu and buttons.
3. Create the privileges from the `RolesAdmin` page and add them to one or more groups from the `GroupsAdmin` page.

## The administration pages

They are reserved to users with the `Admin` privilege.

| Privileges | Groups |
| --- | --- |
| ![List of privileges](docs/img/privilegi.png) | ![List of groups](docs/img/gruppi.png) |

| Users | Details of a group |
| --- | --- |
| ![List of users](docs/img/utenti.png) | ![Details of a group with privileges and users](docs/img/gruppo-dettaglio.png) |

A user is edited by choosing the groups the user belongs to:

![Editing a user](docs/img/utente-modifica.png)

All lists have search, sorting by column and paging, done by the server (`PageSize`).

The pages adapt to narrow screens: on a phone the menu collapses into a button.

<img src="docs/img/telefono.png" alt="List of groups on a narrow screen" width="320">

## The API

| Address | Methods | Who can call it |
| --- | --- | --- |
| `/api/account/me` | GET | everyone |
| `/api/account/login`, `register`, `confirm-email`, `forgot-password`, `reset-password` | POST | everyone |
| `/api/account/logout`, `change-password` | POST | signed-in users |
| `/api/roles`, `/api/roles/{id}`, `/api/roles/all` | GET, POST, PUT, DELETE | `Admin` |
| `/api/groups`, `/api/groups/{id}`, `/api/groups/all` | GET, POST, PUT, DELETE | `Admin` |
| `/api/users`, `/api/users/{id}` | GET, POST, PUT, DELETE | `Admin` |
| `/api/articoli`, `/api/articoli/{id}` | GET | `Admin` or `Articolo_Read` |
| `/api/articoli` | POST | `Articolo_Create` |
| `/api/articoli/{id}` | PUT | `Articolo_Edit` |
| `/api/articoli/{id}` | DELETE | `Articolo_Delete` |

The lists accept `sort` (for example `name`, `name_desc`), `search` and `page`, and answer with `items`, `total`, `page`, `pageSize`, `pageCount`.

Every other address that does not start with `/api` returns the Vue client, which decides which page to show.

## Project structure

| Path | Content |
| --- | --- |
| `IdentityRbacVue.slnx` | Solution with the project `Api/IdentityRbacVue.csproj` |
| `Api/Program.cs` | Configuration: Identity, cookie, password rules, lockout, anti-CSRF, client files |
| `Api/Endpoints/` | The API, one file per subject, and `RequireRoles` |
| `Api/Models/` | User, privilege, group, article (`IdentityModels.cs`) and JSON objects (`Dtos.cs`) |
| `Api/Data/` | `ApplicationDbContext`, migrations and initial data (`DbInitializer`) |
| `Api/Services/ApplicationGroupManager.cs` | All the logic of groups and privileges |
| `Api/Services/EmailService.cs` | Sending of confirmation and password reset emails |
| `ClientApp/src/core/` | API calls (`api.ts`), signed-in user (`auth.ts`), loading of lists and records (`composables.ts`) |
| `ClientApp/src/pages/` | The pages: account, administration, articles |
| `ClientApp/src/shared/` | Error messages, search box, sortable headers, page numbers, form fields |
| `ClientApp/src/router.ts` | Routes, the privilege each one requires and the check before every page change |
| `ClientApp/src/App.vue` | Menu and frame of the pages |
| `dotnet-tools.json`, `nuget.config` | The `dotnet-ef` tool for migrations; nuget.org as the only package source |
| `docs/img/` | The screenshots of this page |
| `Test/prova_rbac.py` | Functional tests of the API |

The API project targets `net10.0` and references version 10.0.16 of `Microsoft.AspNetCore.Identity.EntityFrameworkCore` and `Microsoft.EntityFrameworkCore.SqlServer`. `ClientApp/package.json` asks for Vue `^3.5.48`, Vue Router `^5.7.7`, Vite `^8.4.6`, TypeScript `~6.0.2` and, for the unit tests, Vitest `^5.1.2`. Comments in the code and the messages of the test script are in Italian.

## Installation

The .NET 10 SDK, Node.js 22.22 or later, and SQL Server (LocalDB or Express are fine) are needed.

### Development

In two terminals:

```
dotnet run --project Api
```

```
cd ClientApp
npm install
npm start
```

The client is on `http://localhost:5173` and forwards the `/api` calls to the API on `http://localhost:5055` (`ClientApp/vite.config.ts`), so for the browser it is a single site.

At first start the API creates the database given in `ConnectionStrings:DefaultConnection` (default: `(localdb)\MSSQLLocalDB`, database `IdentityRbacVue`) and inserts:

- the privileges `Admin`, `Articolo_Create`, `Articolo_Read`, `Articolo_Edit`, `Articolo_Delete`;
- the `SuperAdmins` group with the `Admin` privilege and the `Users` group with the four article privileges;
- the administrator user, in the `SuperAdmins` group, if `Seed:AdminEmail` and `Seed:AdminPassword` are configured.

In development the administrator credentials are in `Api/appsettings.Development.json`. In production there is no default password: they must be passed with the environment variables `Seed__AdminEmail` and `Seed__AdminPassword` at first start.

| Sign in | Registration |
| --- | --- |
| ![Login page](docs/img/login.png) | ![Registration page](docs/img/registrazione.png) |

### Publishing

The built client ends up in `Api/wwwroot` and is served by the API: in production there is a single site.

```
cd ClientApp
npm ci
npm run build
cd ..
dotnet publish Api -c Release -o pubblicato
```

The client must be built before `dotnet publish`. `Api/wwwroot` is not in the repository.

### Configuration

| Key | Meaning | Default |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server database | LocalDB |
| `PageSize` | Rows per page in the lists | 5 |
| `PublicUrl` | Address of the site written in the email links | empty |
| `Identity:RefreshSeconds` | How often, in seconds, user and privileges are read again | 0 |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Administrator created on an empty database | empty |
| `Smtp:Host`, `Port`, `EnableSsl`, `UserName`, `Password`, `From` | Mail server | empty |

In production `PublicUrl` must be set (for example `https://rbac.example.com`). If it is empty the links are built with the address of the request, which the caller can forge.

### Mail

Email confirmation and password reset send a link by mail. As long as `Smtp:Host` and `Smtp:From` are empty no email is sent. Only in the `Development` environment, and only for requests made from the local computer, the link is returned to the client, which shows it in the page: this is for trying the application. The SMTP password belongs in user-secrets or in the environment variable `Smtp__Password`, not in `appsettings.json`.

### Changing the database

The tables are created by Entity Framework Core migrations. After a change to the models:

```
dotnet tool restore
dotnet ef migrations add NameOfTheChange --project Api -o Data/Migrations
```

The migration is applied at the next start of the API.

## Rules to know

- Password: at least 8 characters with uppercase, lowercase, digit and symbol.
- After 5 wrong passwords the user stays locked out for 5 minutes (423 response). The initial administrator has lockout disabled.
- The `Admin` privilege cannot be renamed or deleted, and an administrator cannot delete their own user.
- No operation on groups and users can leave the application without a user with the `Admin` privilege: it is rolled back and reported.
- An administrator with only the `Admin` privilege reads the articles but does not create or edit them: to do so the administrator must also be in the `Users` group.
- Users who register by themselves have no groups, hence no privileges, until an administrator assigns them.
- The password reset request answers in the same way also when the email is not registered or not confirmed.

## Differences from IdentityRbacCore

| | IdentityRbacCore | IdentityRbacVue |
| --- | --- | --- |
| Interface | Razor pages generated by the server (MVC) | Vue client in the browser |
| Server | MVC controllers with views | Minimal API that answers only JSON |
| Not signed in / without privilege | Redirect to login / 403 page | 401 / 403 responses; the client takes the user to login and to the 403 page |
| Anti-CSRF | Hidden field in the forms | `XSRF-TOKEN` cookie and `X-XSRF-TOKEN` header |
| Lists | One HTML page per request | JSON data, search and sorting without reloading the page |
| Links in the emails | Address of the request | `PublicUrl`, if set |

Database tables, rules and group logic are the same.

## Tests

**API.** `Test/prova_rbac.py` runs 157 checks against the running site, calling the API as the client does, and verifies the result directly in the database with `sqlcmd`: 401 and 403 for every combination of privileges, recomputation of privileges when groups and users change, immediate effect on open sessions, deletions without orphan rows, protection of the last administrator, registration, password change, user lockout, anti-CSRF token, `HttpOnly` cookie. It creates and deletes its own data, all with names starting with `zz`.

```
cd ClientApp && npm run build && cd ..
set RBAC_ADMIN_USER=<administrator email>
set RBAC_ADMIN_PW=<administrator password>
dotnet run --project Api --urls http://localhost:5992
python Test\prova_rbac.py http://localhost:5992 "(localdb)\MSSQLLocalDB" IdentityRbacVue
```

Python 3 and `sqlcmd` are needed. The script changes the given database: it must be used only on a development database.

**Client.** `npm test` in `ClientApp` runs 10 unit tests on the API calls: anti-CSRF token, errors, 401 and 403, return address after sign-in.

![Output of the client unit tests: 10 passed out of 10](docs/img/test-client.png)

The picture is the run of 30 December 2026 on a copy of the repository, with Node.js 26.1 and the packages of `package-lock.json`: `npm test -- --reporter=verbose`, 10 tests passed out of 10 (the line with the local folder is cut). The names of the tests are in Italian.

Result of 26 December 2026, with .NET 10.0.16, Vue 3.5, Vite 8.4, Node.js 24.17 and SQL Server 2019 LocalDB on a database created from scratch:

- 157 API checks passed out of 157;
- 10 client unit tests passed out of 10;
- interface tried by hand in Chrome: sign-in with return to the requested page, error shown in the form, creation, sorting, editing and deletion of a group, sign-out;
- the Vite development server (`npm start`) reaches the API through the proxy: sign-in and reading work;
- the published version, in `Production` mode, does not return the confirmation and password reset links.

Not tested: SQL Server in full or Express edition, actual sending of emails, publishing on IIS or behind a proxy, browsers other than Chrome.

## References

The idea of groups on top of Identity roles comes from these articles by John Atten:

- [ASP.NET Identity 2.0: Implementing Group-Based Permissions Management](http://johnatten.com/2014/08/10/asp-net-identity-2-0-implementing-group-based-permissions-management/)
- [ASP.NET Identity 2.0: Extending Identity Models and Using Integer Keys Instead of Strings](http://johnatten.com/2014/07/13/asp-net-identity-2-0-extending-identity-models-and-using-integer-keys-instead-of-strings/)
