import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { AuthResponse, Department } from '../models/auth.models';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private apiUrl = 'http://localhost:5001/api/auth'; // Backend portuna göre güncellenebilir

  constructor(private http: HttpClient) {}

  login(username: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.apiUrl}/login`, { username, password }).pipe(
      tap(res => {
        localStorage.setItem('retriva_token', res.token);
        localStorage.setItem('retriva_user', res.username);
        localStorage.setItem('retriva_dept', res.department.toString());
      })
    );
  }

  logout() {
    localStorage.clear();
  }

  getToken(): string | null {
    return localStorage.getItem('retriva_token');
  }

  getDepartment(): Department {
    const dept = localStorage.getItem('retriva_dept');
    return dept ? parseInt(dept, 10) : Department.General;
  }

  isLoggedIn(): boolean {
    return !!this.getToken();
  }
}