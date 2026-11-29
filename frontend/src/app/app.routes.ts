import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth/auth.guards';

const loadAuthPage = () =>
  import('./features/auth/auth-page.component').then((authPageModule) => authPageModule.AuthPageComponent);

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'tasks' },
  {
    path:          'login',
    canActivate:   [guestGuard],
    data:          { mode: 'login' },
    title:         'Sign in · Task Manager',
    loadComponent: loadAuthPage,
  },
  {
    path:          'register',
    canActivate:   [guestGuard],
    data:          { mode: 'register' },
    title:         'Create account · Task Manager',
    loadComponent: loadAuthPage,
  },
  {
    path:        'tasks',
    canActivate: [authGuard],
    title:       'My tasks · Task Manager',
    loadComponent: () =>
      import('./features/tasks/tasks-page.component').then((tasksPageModule) => tasksPageModule.TasksPageComponent),
  },
  { path: '**', redirectTo: 'tasks' },
];
