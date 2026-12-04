import { AppProtocol, ApplicationKind } from '../../../core/models';

/** A choice in the "register application" form: protocol plus, for OIDC/OAuth, the client kind. */
export interface NewAppType {
  id: string;
  label: string;
  hint: string;
  protocol: AppProtocol;
  kind?: ApplicationKind;
}
