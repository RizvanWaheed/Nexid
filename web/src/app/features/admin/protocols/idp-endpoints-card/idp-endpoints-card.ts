import { Component, input } from '@angular/core';
import { IdpEndpoints } from '../models/idp-endpoints';
import { NxDatePipe, TranslatePipe, tk } from '../../../../core/i18n';

/** Nexid's SAML IdP / SP endpoints and signing certificates, to enter at the partner. */
@Component({
  selector: 'nx-idp-endpoints',
  imports: [TranslatePipe, NxDatePipe],
  templateUrl: './idp-endpoints-card.html',
  styleUrl: './idp-endpoints-card.scss',
})
export class IdpEndpointsCard {
  readonly endpoints = input<IdpEndpoints | null>(null);
  readonly role = input<'idp' | 'sp'>('idp');
  readonly title = input<string>(tk('Nexid identity provider'));
}
