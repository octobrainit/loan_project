# syntax=docker/dockerfile:1

# ---------------------------------------------------------------------------
# Build stage — compile the Angular 19 app to static assets.
# ---------------------------------------------------------------------------
FROM node:20-alpine AS build
WORKDIR /app

# Install dependencies first to leverage Docker layer caching.
COPY package.json package-lock.json* ./
RUN npm install --legacy-peer-deps

# Build the production bundle (api/keycloak URLs are browser-facing and baked
# at build time — see src/environments/environment.ts).
COPY . .
RUN npm run build

# ---------------------------------------------------------------------------
# Runtime stage — serve the static bundle with nginx (SPA fallback).
# ---------------------------------------------------------------------------
FROM nginx:1.27-alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/temp/browser /usr/share/nginx/html
EXPOSE 80
HEALTHCHECK --interval=15s --timeout=5s --retries=5 \
  CMD wget -qO- http://localhost/ >/dev/null 2>&1 || exit 1
CMD ["nginx", "-g", "daemon off;"]
