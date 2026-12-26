import { Injectable } from '@angular/core';
import { environment } from '../../environments/environment';

/** Where the Identity API lives and the shared key it expects. Nothing here is user-editable. */
@Injectable({ providedIn: 'root' })
export class ConnectionService {
  /** Hosted as admin.<domain> → the API is identity.<domain>; anywhere else (local dev) → localhost:5106. */
  readonly url = location.hostname.startsWith('admin.')
    ? `${location.protocol}//identity.${location.hostname.slice('admin.'.length)}`
    : 'http://localhost:5106';

  readonly restKey = environment.restKey;

  constructor() {
    // Older builds let people type these in; drop what they stored.
    try { localStorage.removeItem('tkdhub.admin.connection'); } catch { /* ignore */ }
  }
}
