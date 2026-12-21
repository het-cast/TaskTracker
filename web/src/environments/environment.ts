import { EnvironmentConfig } from './environment-config';

// Production values (the default). `ng serve` / development builds swap this file for
// environment.development.ts via `fileReplacements` in angular.json.
export const environment: EnvironmentConfig = {
  production: true,
  appName: 'TaskTracker',
  apiBaseUrl: '/api',
};
