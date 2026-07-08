import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { authGuard } from './guards/auth-guard';
import { Login } from './components/login/login';
import { Dashboard } from './components/dashboard/dashboard';

const routes: Routes = [
  { path: 'login', component: Login },
  {
    path: 'dashboard',
    // Bir sonraki adımda oluşturacağımız ana yönetim paneli bileşeni
    component: Dashboard,
    canActivate: [authGuard]
  },
  { path: '', redirectTo: '/login', pathMatch: 'full' },
  { path: '**', redirectTo: '/login' }
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }
