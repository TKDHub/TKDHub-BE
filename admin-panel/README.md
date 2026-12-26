# TKDHub Identity Admin

Angular 20 console for the Identity service: users, roles, branch access, organization details and error logs.
Only a center **owner** (role `SuberAdmin`) can sign in.

## Run locally

```powershell
cd admin-panel
npm install
npm start            # http://localhost:4200
```

Start the Identity API on `http://localhost:5106` (its `AllowedOrigins` already includes `http://localhost:4200`).
On the sign-in screen open **Connection**, enter the API URL and the service's `X-Rest-Key`, then sign in.
Both are kept in the browser's local storage — never in the repository.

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
