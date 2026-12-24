import { Routes } from '@angular/router';
import { authGuard } from './auth.guard';
import { BoardComponent } from './pages/board.component';
import { LoginComponent } from './pages/login.component';
import { ProjectsComponent } from './pages/projects.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'projects', component: ProjectsComponent, canActivate: [authGuard] },
  { path: 'projects/:projectId/boards/:boardId', component: BoardComponent, canActivate: [authGuard] },
  { path: '', pathMatch: 'full', redirectTo: 'projects' },
  { path: '**', redirectTo: 'projects' },
];
