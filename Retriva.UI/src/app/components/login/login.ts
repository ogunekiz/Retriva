import { Component } from '@angular/core';
import { AuthService } from '../../services/auth.service';
import { Router } from '@angular/router';

@Component({
  selector: 'app-login',
  templateUrl: './login.html',
  styleUrl: './login.css',
standalone: false
})
export class Login {
  username = '';
  password = '';
  errorMessage = '';

  constructor(private authService: AuthService, private router: Router) {}

  onLogin() {
    if (!this.username || !this.password) {
      this.errorMessage = 'Lütfen tüm alanları doldurun.';
      return;
    }

    this.authService.login(this.username, this.password).subscribe({
      next: () => {
        // Giriş başarılıysa ana panele (dashboard) yönlendir
        this.router.navigate(['/dashboard']);
      },
      error: (err) => {
        this.errorMessage = 'Giriş başarısız. Kullanıcı adı veya şifre hatalı.';
        console.error(err);
      }
    });
  }
}
