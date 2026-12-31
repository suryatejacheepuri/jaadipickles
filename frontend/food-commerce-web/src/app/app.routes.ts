import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard, staffGuard, staffGuestGuard } from './core/auth/auth.guards';
import { SiteShell } from './layout/site-shell';

export const routes: Routes = [
  {
    path: 'auth',
    loadComponent: () => import('./features/auth/auth-layout').then((m) => m.AuthLayout),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'login' },
      {
        path: 'login',
        canActivate: [guestGuard],
        loadComponent: () => import('./features/auth/login.page').then((m) => m.LoginPage),
      },
      {
        path: 'signup',
        canActivate: [guestGuard],
        loadComponent: () => import('./features/auth/signup.page').then((m) => m.SignupPage),
      },
      {
        path: 'forgot-password',
        loadComponent: () => import('./features/auth/recovery.pages').then((m) => m.ForgotPasswordPage),
      },
      {
        path: 'reset-password',
        loadComponent: () => import('./features/auth/recovery.pages').then((m) => m.ResetPasswordPage),
      },
      {
        path: 'verify-email',
        loadComponent: () => import('./features/auth/recovery.pages').then((m) => m.VerifyEmailPage),
      },
    ],
  },
  // Must be registered before the SiteShell empty-path route; its ** child would otherwise swallow /admin.
  {
    path: 'admin',
    canActivate: [roleGuard('Admin', 'CatalogManager', 'OrderManager', 'Staff')],
    loadComponent: () => import('./features/admin/admin-layout').then((m) => m.AdminLayout),
    children: [
      { path: '', pathMatch: 'full', loadComponent: () => import('./features/admin/admin-dashboard.page').then((m) => m.AdminDashboardPage) },
      { path: 'categories', loadComponent: () => import('./features/admin/admin-categories.page').then((m) => m.AdminCategoriesPage) },
      {
        path: 'categories/:categoryId',
        loadComponent: () => import('./features/admin/admin-category-detail.page').then((m) => m.AdminCategoryDetailPage),
      },
      { path: 'products', loadComponent: () => import('./features/admin/admin-products.page').then((m) => m.AdminProductsPage) },
      {
        path: 'products/:productId',
        loadComponent: () => import('./features/admin/admin-product-detail.page').then((m) => m.AdminProductDetailPage),
      },
      { path: 'pricing', loadComponent: () => import('./features/admin/admin-pricing.page').then((m) => m.AdminPricingPage) },
      { path: 'banners', loadComponent: () => import('./features/admin/admin-banners.page').then((m) => m.AdminBannersPage) },
      { path: 'orders', loadComponent: () => import('./features/admin/admin-orders.page').then((m) => m.AdminOrdersPage) },
      {
        path: 'orders/:orderId',
        loadComponent: () => import('./features/admin/admin-order-detail.page').then((m) => m.AdminOrderDetailPage),
      },
      {
        path: 'staff',
        canActivate: [roleGuard('Admin')],
        loadComponent: () => import('./features/admin/admin-staff.page').then((m) => m.AdminStaffPage),
      },
    ],
  },
  {
    path: 'staff',
    children: [
      {
        path: 'login',
        canActivate: [staffGuestGuard],
        loadComponent: () => import('./features/staff/staff-login.page').then((m) => m.StaffLoginPage),
      },
      {
        path: 'counter',
        canActivate: [staffGuard],
        loadComponent: () => import('./features/staff/staff-counter.page').then((m) => m.StaffCounterPage),
      },
      { path: '', pathMatch: 'full', redirectTo: 'counter' },
    ],
  },
  {
    path: '',
    component: SiteShell,
    children: [
      { path: '', pathMatch: 'full', loadComponent: () => import('./features/home/home.page').then((m) => m.HomePage) },
      { path: 'shop', loadComponent: () => import('./features/shop/shop.page').then((m) => m.ShopPage) },
      {
        path: 'categories/:slug',
        loadComponent: () => import('./features/categories/category.page').then((m) => m.CategoryPage),
      },
      {
        path: 'products/:slug',
        loadComponent: () => import('./features/product/product.page').then((m) => m.ProductPage),
      },
      { path: 'cart', loadComponent: () => import('./features/cart/cart.page').then((m) => m.CartPage) },
      {
        path: 'checkout',
        canActivate: [authGuard],
        loadComponent: () => import('./features/checkout/checkout.page').then((m) => m.CheckoutPage),
      },
      {
        path: 'checkout/payment/:orderId',
        canActivate: [authGuard],
        loadComponent: () => import('./features/checkout/checkout-payment.page').then((m) => m.CheckoutPaymentPage),
      },
      {
        path: 'checkout/complete/:orderId',
        canActivate: [authGuard],
        loadComponent: () => import('./features/checkout/checkout-complete.page').then((m) => m.CheckoutCompletePage),
      },
      { path: 'about', loadComponent: () => import('./features/static/about.page').then((m) => m.AboutPage) },
      { path: 'contact', loadComponent: () => import('./features/static/contact.page').then((m) => m.ContactPage) },
      {
        path: 'account',
        canActivate: [authGuard],
        loadComponent: () => import('./features/account/account.page').then((m) => m.AccountPage),
      },
      {
        path: 'account/orders',
        canActivate: [authGuard],
        loadComponent: () => import('./features/account/account-orders.page').then((m) => m.AccountOrdersPage),
      },
      {
        path: 'account/orders/:orderId',
        canActivate: [authGuard],
        loadComponent: () => import('./features/account/account-order-detail.page').then((m) => m.AccountOrderDetailPage),
      },
      {
        path: 'design-system',
        loadComponent: () => import('./features/design-system/design-system.page').then((m) => m.DesignSystemPage),
      },
      { path: '**', loadComponent: () => import('./features/not-found/not-found.page').then((m) => m.NotFoundPage) },
    ],
  },
];
