# ---- Stage 1: Build ----
# Node.js LTS on Alpine (pinned version for reproducible builds)
FROM node:26.13.1-alpine AS build

# Working directory inside the container
WORKDIR /app

# Copy dependency manifests first to leverage Docker layer caching
COPY /frontend/package.json /frontend/package-lock.json /app/

# Install exact dependency versions from package-lock.json
RUN npm ci

# Copy the rest of the source code
COPY /frontend/ .

# Google OAuth Client ID is embedded into the JS bundle at build time (Vite reads VITE_* vars).
# Passed from CI with --build-arg; it is public (visible in the browser), not a secret.
ARG VITE_GOOGLE_CLIENT_ID
ENV VITE_GOOGLE_CLIENT_ID=$VITE_GOOGLE_CLIENT_ID

# Build the production bundle
RUN npm run build

# ---- Stage 2: Serve ----
# Nginx stable on Alpine to serve static files
FROM nginx:1.30.7-alpine

# Base image may lag behind Alpine security fixes: upgrade OS packages at build time
RUN apk upgrade --no-cache

# Copy only the built files from the build stage
COPY --from=build /app/dist /usr/share/nginx/html

# Replace default nginx config: SPA fallback to index.html, hide nginx version
COPY /frontend/nginx-conf/default.conf /etc/nginx/conf.d/default.conf