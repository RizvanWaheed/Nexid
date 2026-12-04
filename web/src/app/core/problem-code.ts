import { HttpErrorResponse } from '@angular/common/http';

export function problemCode(err: unknown): string | undefined {
  return err instanceof HttpErrorResponse ? (err.error as { code?: string } | null)?.code : undefined;
}
