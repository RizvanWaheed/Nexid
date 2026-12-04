export interface CertificateView {
  thumbprint: string;
  notAfter: string;
  active: boolean;
  pem: string;
}
