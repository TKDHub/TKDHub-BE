# TKDHub Identity Admin

Angular 20 console for the Identity service: users, roles, branch access, organization details and error logs.
Only a center **owner** (role `SuberAdmin`) or the platform **Root** (role `Root`, id 5) can sign in.

- **Root** sits above every owner: sees and manages all tenants, users and branches, creates new centers (tenant + owner + first branch) and users in any center, and is the only role that can read error logs or grant Root.
- **Owner** sees and manages everything in their own center only; there is no public sign-up.
- Root is seeded from config at Identity startup: set `RootUser__Username`, `RootUser__Email` and `RootUser__Password` (created once, in a "Platform" tenant).

## Run locally

```powershell
cd admin-panel
npm install
npm start            # http://localhost:4200
```

Start the Identity API on `http://localhost:5106` (its `AllowedOrigins` already includes `http://localhost:4200`).
The panel talks to `http://localhost:5106` locally and to `identity.<domain>` when served from `admin.<domain>`.

New centers are created by Root from the **Tenants** page (**New center**): it creates the tenant, the owner account and (optionally) a first branch.

### REST key
The Identity API's `X-Rest-Key` is built into the bundle from `src/environments/environment.ts` (the local dev key).
The Docker build overrides it with the `REST_KEY` build argument, which `docker-compose.yml` takes from the server's `.env`.
It is visible to anyone who opens the site, so it only keeps casual clients out; authorization is the JWT.

## What it does

| Page | Uses |
|---|---|
| Dashboard | users/branches/error counts |
| Users | `POST /api/User/search`, `GET/PUT/DELETE /api/User/{id}`, `POST /api/Authentication/register` |
| Roles & permissions | role cards, members per role, capability matrix |
| Branches | `POST /api/Branches/search`, create / update / delete |
| Organization | `POST /api/Tenants/search`, `PUT /api/Tenants` |
| Error logs | `POST /api/ErrorLogs/search`, `POST /api/ErrorLogs/resolve` |
| Settings | change password, theme, connection |

Per-user branch assignment uses the optional `branchIds` field of `PUT /api/User/{id}`
(omit it to leave branches unchanged; send `[]` to remove them all).

## Production

`Dockerfile` builds the app and serves it with nginx. Add the panel's public origin to the Identity API's
`AllowedOrigins` setting (e.g. `AllowedOrigins__0=https://admin.example.com`) so the browser may call it.
