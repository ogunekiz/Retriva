export enum Department {
  General = 0,
  HR = 1,
  Finance = 2,
  IT = 3
}

export interface AuthResponse {
  token: string;
  username: string;
  department: Department;
}