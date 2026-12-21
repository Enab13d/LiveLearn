import { SchemaPath, validate } from '@angular/forms/signals';

// minLength() counts the raw value, but forms send it trimmed: a trailing space or newline would
// pass here and fail the backend's MinimumLength. An empty value is left to required().
export function trimmedMinLength(path: SchemaPath<string>, min: number, message: string): void {
  validate(path, ({ value }) => {
    const length = value().trim().length;
    return value() !== '' && length < min ? { kind: 'minLength', message } : undefined;
  });
}
