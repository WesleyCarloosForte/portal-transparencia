# syntax=docker/dockerfile:1
# Node: 24 LTS (Angular 22 exige ^22.22.3 || ^24.15.0 || >=26). Imagen fijada por major.
FROM node:24-alpine AS deps
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund

FROM deps AS test
COPY . .
# Pruebas unitarias (Vitest + jsdom, runner por defecto de Angular 22), sin navegador.
RUN npm test -- --no-watch

FROM deps AS build
COPY . .
RUN npm run build

FROM nginxinc/nginx-unprivileged:1.28-alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY nginx-security-headers.conf /etc/nginx/snippets/security-headers.conf
COPY --from=build /app/dist/web/browser /usr/share/nginx/html
EXPOSE 8080
