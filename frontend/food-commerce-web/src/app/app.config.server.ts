import { mergeApplicationConfig, ApplicationConfig } from '@angular/core';
import { provideServerRendering, withRoutes } from '@angular/ssr';
import { API_BASE_URL } from './core/api/api';
import { AZURE_APP_SERVICE_API_BASE } from './core/api/resolve-api-base-url';
import { SITE_BASE_URL } from './core/seo/site-url';
import { appConfig } from './app.config';
import { serverRoutes } from './app.routes.server';

const localSsrApi = 'http://127.0.0.1:5080/api/v1';
const serverApiBase = (
  process.env['SSR_API_BASE_URL'] ??
  (process.env['NODE_ENV'] === 'production' ? AZURE_APP_SERVICE_API_BASE : localSsrApi)
).replace(/\/$/, '');
const serverSiteBase = (process.env['SITE_BASE_URL'] ?? 'http://127.0.0.1:4000').replace(/\/$/, '');

const serverConfig: ApplicationConfig = {
  providers: [
    provideServerRendering(withRoutes(serverRoutes)),
    { provide: API_BASE_URL, useValue: serverApiBase },
    { provide: SITE_BASE_URL, useValue: serverSiteBase },
  ],
};

export const config = mergeApplicationConfig(appConfig, serverConfig);
