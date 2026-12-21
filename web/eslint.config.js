// @ts-check
const eslint = require('@eslint/js');
const { defineConfig } = require('eslint/config');
const tseslint = require('typescript-eslint');
const angular = require('angular-eslint');

// Lints code quality only. Formatting is Prettier's job (`npm run format`), so no style rules here.
module.exports = defineConfig([
  {
    files: ['**/*.ts'],
    extends: [
      eslint.configs.recommended,
      tseslint.configs.recommended, // includes no-explicit-any = error (web/CLAUDE.md §5)
      tseslint.configs.stylistic,
      angular.configs.tsRecommended,
    ],
    processor: angular.processInlineTemplates,
    rules: {
      '@angular-eslint/directive-selector': [
        'error',
        { type: 'attribute', prefix: 'app', style: 'camelCase' },
      ],
      '@angular-eslint/component-selector': [
        'error',
        { type: 'element', prefix: 'app', style: 'kebab-case' },
      ],
      // Project conventions (web/CLAUDE.md) that the recommended sets don't switch on:
      eqeqeq: 'error', // §5: === only
      '@typescript-eslint/explicit-module-boundary-types': 'error', // §5: explicit types on exported APIs
      '@angular-eslint/prefer-signals': 'error', // §6: input()/output()/viewChild() signal APIs
      '@angular-eslint/prefer-output-emitter-ref': 'error', // §6: output(), not @Output() EventEmitter
      '@angular-eslint/prefer-host-metadata-property': 'error', // §6: host: {} not @HostBinding/@HostListener
      '@angular-eslint/use-injectable-provided-in': 'error', // §7: services say where they are provided
      '@angular-eslint/no-global-document': 'error', // §14: no direct DOM access
    },
  },
  {
    files: ['**/*.html'],
    extends: [angular.configs.templateRecommended, angular.configs.templateAccessibility],
    rules: {
      '@angular-eslint/template/no-any': 'error', // §5: no $any() escape hatch in templates
      '@angular-eslint/template/button-has-type': 'error', // §11: explicit button type (no accidental submits)
      '@angular-eslint/template/prefer-self-closing-tags': 'error',
      '@angular-eslint/template/prefer-ngsrc': 'error', // §6: NgOptimizedImage
    },
  },
]);
