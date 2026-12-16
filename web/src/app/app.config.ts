import { ApplicationConfig, LOCALE_ID, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors, withXsrfConfiguration } from '@angular/common/http';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';
import { AuthService } from './core/auth/auth.service';
import { credentialsInterceptor } from './core/http/credentials.interceptor';
import { errorInterceptor } from './core/http/error.interceptor';
import { NOMBRE_COOKIE_XSRF, NOMBRE_HEADER_XSRF } from './core/http/api-config';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(
      // XSRF nativo de HttpClient: cookie XSRF-TOKEN -> header X-XSRF-TOKEN (solo mutaciones, mismo origen).
      withXsrfConfiguration({ cookieName: NOMBRE_COOKIE_XSRF, headerName: NOMBRE_HEADER_XSRF }),
      withInterceptors([credentialsInterceptor, errorInterceptor]),
    ),
    { provide: LOCALE_ID, useValue: 'es-PY' },
    provideAppInitializer(() => inject(AuthService).iniciar()),
  ],
};
