// Oggetti scambiati in JSON con le API (vedi Api/Models/Dtos.cs)

export interface Paged<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
  pageCount: number;
}

export interface Me {
  authenticated: boolean;
  id: number;
  email: string;
  name: string | null;
  surName: string | null;
  groups: string[];
  roles: string[];
}

export interface LinkResponse {
  link: string | null;
}

export interface NamedItem {
  id: number;
  name: string;
}

export interface Role {
  id: number;
  name: string;
}

export interface User {
  id: number;
  email: string;
  name: string | null;
  surName: string | null;
}

export interface RoleDetails extends Role {
  users: User[];
}

export interface Group {
  id: number;
  name: string;
  description: string | null;
}

export interface GroupDetails extends Group {
  roles: string[];
  users: User[];
}

export interface UserDetails extends User {
  groups: NamedItem[];
}

export interface Articolo {
  id: number;
  titolo: string;
  testo: string;
}

export interface ListQuery {
  sort: string;
  search: string;
  page: number;
}
