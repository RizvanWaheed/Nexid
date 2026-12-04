export interface AcsEndpoint {
  url: string;
  index: number;
  isDefault: boolean;
  binding: 'Post' | 'Redirect';
}
