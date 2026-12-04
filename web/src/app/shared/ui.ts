import { StatusBadge } from './status-badge/status-badge';
import { AlertBox } from './alert-box/alert-box';
import { AgoPipe } from './ago.pipe';
import { WordsPipe } from './words.pipe';

export const UI = [StatusBadge, AlertBox, AgoPipe, WordsPipe] as const;

// Re-exported so existing imports keep working; each symbol lives in its own file.
export { StatusBadge } from './status-badge/status-badge';
export { AlertBox } from './alert-box/alert-box';
export { AgoPipe } from './ago.pipe';
export { WordsPipe } from './words.pipe';
