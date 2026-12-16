import { SchemaPath, validate } from '@angular/forms/signals';

// required() accepts a value of spaces only, which the backend's NotEmpty rejects; this catches it.
// Pair it with required(), which keeps the field marked as required.
export function notBlank(path: SchemaPath<string>, message: string): void {
  validate(path, ({ value }) =>
    value() !== '' && value().trim() === '' ? { kind: 'blank', message } : undefined,
  );
}
