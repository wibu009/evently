# One image recipe, three apps: build with --build-arg APP=storefront|studio|console.
# Vite bakes env vars in at build time; the values must be resolvable from the browser.
# .env files are not copied (.dockerignore), so the per-app OIDC client and LoA are set here.
FROM node:22-alpine AS build

ARG APP=storefront
ARG VITE_API_BASE_URL=http://localhost:5000
ARG VITE_TICKETING_BASE_URL=http://localhost:5004
ARG VITE_OIDC_AUTHORITY=http://localhost:18080/realms/evently
ARG VITE_STOREFRONT_URL=http://localhost:3000
ARG VITE_STUDIO_URL=http://localhost:3001
ARG VITE_CONSOLE_URL=http://localhost:3002

WORKDIR /app

COPY package.json package-lock.json* ./
RUN npm ci

COPY . .

ENV VITE_API_BASE_URL=$VITE_API_BASE_URL \
    VITE_TICKETING_BASE_URL=$VITE_TICKETING_BASE_URL \
    VITE_OIDC_AUTHORITY=$VITE_OIDC_AUTHORITY \
    VITE_STOREFRONT_URL=$VITE_STOREFRONT_URL \
    VITE_STUDIO_URL=$VITE_STUDIO_URL \
    VITE_CONSOLE_URL=$VITE_CONSOLE_URL

RUN case "$APP" in \
      studio)  export VITE_APP=studio VITE_OIDC_CLIENT_ID=evently-studio VITE_OIDC_ACR_VALUES=2 ;; \
      console) export VITE_APP=console VITE_OIDC_CLIENT_ID=evently-console VITE_OIDC_ACR_VALUES=2 ;; \
      *)       export VITE_APP=storefront VITE_OIDC_CLIENT_ID=evently-public-client ;; \
    esac \
    && npx tsc -b && npx vite build --mode "$APP"

# Serve stage: static SPA behind nginx with an index.html fallback.
FROM nginx:1.27-alpine

ARG APP=storefront
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/${APP} /usr/share/nginx/html

EXPOSE 80
