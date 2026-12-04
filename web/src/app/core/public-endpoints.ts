import { absoluteUrl } from './absolute-url';
import { API } from './api-endpoints';

/** The issuer's standards endpoints as absolute URLs, for showing to administrators who configure client applications. */
export function publicEndpoints() {
  return {
    discovery: absoluteUrl(API.protocol.discovery),
    authorize: absoluteUrl(API.protocol.authorize),
    token: absoluteUrl(API.protocol.token),
    introspect: absoluteUrl(API.protocol.introspect),
    jwks: absoluteUrl(API.protocol.jwks),
    deviceAuthorization: absoluteUrl(API.protocol.deviceAuthorization),
    deviceVerification: absoluteUrl(API.protocol.deviceVerification),
  };
}
