import { Injectable } from '@angular/core';
import { HttpInterceptor, HttpRequest, HttpHandler, HttpEvent, HttpErrorResponse } from '@angular/common/http';
import { Observable, catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';

@Injectable()
export class JwtInterceptor implements HttpInterceptor {
  constructor(private authService: AuthService) {}

  intercept(request: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    const token = this.authService.getToken();

    // Eğer token varsa, HTTP istek başlığına Authorization ekle
    if (token) {
      request = request.clone({
        setHeaders: {
          Authorization: `Bearer ${token}`
        }
      });
    }

    return next.handle(request).pipe(
      catchError((error: HttpErrorResponse) => {
        if (error.status === 403) {
          // alert('HATA: Bu departmana ait verilere erişim veya işlem yetkiniz bulunmamaktadır!');
        } else if (error.status === 401) {
          alert('Oturum süreniz dolmuş veya geçersiz.');
          this.authService.logout();
        }
        return throwError(() => error);
      })
    );
  }
}