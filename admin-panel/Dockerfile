# Build the SPA, then serve it with nginx.
FROM node:22-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
# The Identity REST key is baked into the bundle at build time (see src/environments/environment.ts).
ARG REST_KEY=""
RUN [ -z "$REST_KEY" ] || echo "export const environment = { restKey: '$REST_KEY' };" > src/environments/environment.ts
RUN npx ng build --configuration production

FROM nginx:1.27-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/admin-panel/browser /usr/share/nginx/html
EXPOSE 80
