import { Component, OnInit } from '@angular/core';
import { AuthService } from '../../services/auth.service';
import { HttpClient } from '@angular/common/http';
import { Department } from '../../models/auth.models';

@Component({
  selector: 'app-dashboard',
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
  standalone: false
})
export class Dashboard implements OnInit {
  // Kullanıcı bilgileri
  username = '';
  userDepartment!: Department;
  departmentName = '';

  // Döküman Yükleme State
  selectedFile: File | null = null;
  targetDepartment!: Department;
  uploadMessage = '';

  // Chat State
  question = '';
  chatHistory: { q: string; a: string; source: string }[] = [];
  isChatLoading = false;

  private baseApiUrl = 'http://localhost:5001/api'; // Backend URL'iniz

  constructor(private authService: AuthService, private http: HttpClient) { }

  ngOnInit() {
    this.username = localStorage.getItem('retriva_user') || 'Kullanıcı';
    this.userDepartment = this.authService.getDepartment();
    this.targetDepartment = this.userDepartment; // Varsayılan olarak kendi departmanını seçtiriyoruz
    this.departmentName = Department[this.userDepartment];
  }

  // Dosya Seçimi Kontrolü
  onFileSelected(event: any) {
    this.selectedFile = event.target.files[0] as File;
  }

  // API'ye Döküman Yükleme Akışı
  onUpload() {
    if (!this.selectedFile) {
      this.uploadMessage = 'Lütfen önce bir dosya seçin.';
      return;
    }

    const formData = new FormData();
    formData.append('file', this.selectedFile);
    formData.append('targetDepartment', this.targetDepartment.toString());

    this.uploadMessage = 'Dosya işleniyor, lütfen bekleyin...';

    this.http.post(`${this.baseApiUrl}/document/upload`, formData).subscribe({
      next: (res: any) => {
        this.uploadMessage = 'Başarılı: ' + res.message;
        this.selectedFile = null;
      },
      error: (err: any) => {
        this.uploadMessage = 'Yükleme başarısız oldu.';
        console.error(err);
      }
    });
  }

  // RAG Pipeline Üzerinden Soru Sorma Akışı
  onAsk() {
    if (!this.question.trim()) return;

    const userQuestion = this.question;
    this.question = '';
    this.isChatLoading = true;

    // Arayüze soruyu anında ekle
    this.chatHistory.push({ q: userQuestion, a: 'Düşünüyor...', source: '' });

    this.http.post(`${this.baseApiUrl}/chat/ask`, JSON.stringify(userQuestion), {
      headers: { 'Content-Type': 'application/json' }
    }).subscribe({
      next: (res: any) => {
        // En son eklenen "Düşünüyor..." kaydını gerçek cevapla güncelle
        const lastIndex = this.chatHistory.length - 1;
        this.chatHistory[lastIndex].a = res.answer || 'Cevap üretilemedi.';
        this.chatHistory[lastIndex].source = res.source || 'Bilinmeyen Kaynak';
        this.isChatLoading = false;
      },
      error: (err: any) => {
        const lastIndex = this.chatHistory.length - 1;

        // Varsayılan bir hata mesajı belirliyoruz (Fallback)
        let errorMessage = 'Bir hata oluştu. Lütfen daha sonra tekrar deneyiniz.';

        // 1. ÖNCELİK: Eğer HTTP 403 (Forbidden/Forbid) döndüyse yetki ihlali mesajını yakala
        if (err && err.status === 403) {
          errorMessage = typeof err.error === 'string' ? err.error : 'Bu departmanın dökümanlarını sorgulamaya yetkiniz bulunmamaktadır.';
        }
        // 2. ÖNCELİK: Eğer backend direkt düz bir hata metni döndüyse (BadRequest("Mesaj") veya StatusCode(500, "Mesaj"))
        else if (err && typeof err.error === 'string') {
          errorMessage = err.error;
        }
        // 3. ÖNCELİK: Eğer backend hata mesajını bir obje içinde sarmalayıp döndüyse (Örn: { message: "..." })
        else if (err && err.error && err.error.message) {
          errorMessage = err.error.message;
        }

        // Arayüze backend'den tam olarak süzülen mesajı basıyoruz
        this.chatHistory[lastIndex].a = errorMessage;
        this.isChatLoading = false;

        console.error('Sistem Hata Detayı:', err);
      }
    });
  }

  onLogout() {
    this.authService.logout();
    window.location.reload();
  }
}