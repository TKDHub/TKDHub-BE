/**
 * Build-time settings. `restKey` is the Identity API's shared X-Rest-Key; it ships inside the
 * bundle (a browser app cannot hide it), so it only keeps casual clients out — real protection is the JWT.
 * The Docker build overwrites this file from the REST_KEY build argument; this default is the local dev key.
 */
export const environment = {
  restKey: '3be9ef27e598ed4d8d8b1b73f3d34147352563b931995b0b3411abb807b718d7',
};
