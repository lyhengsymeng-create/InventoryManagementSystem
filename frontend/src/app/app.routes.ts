
import { Routes } from '@angular/router';

import { authGuard } from './guards/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Sign In | InventoryFlow',
    loadComponent: () =>
      import('./login/login').then(
        (component) => component.Login
      ),
  },
  {
    path: 'products',
    title: 'Products | InventoryFlow',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./product-list/product-list').then(
        (component) => component.ProductList
      ),
  },
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'products',
  },
  {
    path: '**',
    redirectTo: 'products',
  },
];

