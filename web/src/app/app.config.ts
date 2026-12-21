import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';

// The app's composition root, like Program.cs: every app-wide provider is registered here.
// Zoneless change detection needs no provider: it is the default for new Angular 22 apps.
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // withComponentInputBinding(): route params/query params bind to component input() signals.
    provideRouter(routes, withComponentInputBinding()),
  ],
};
