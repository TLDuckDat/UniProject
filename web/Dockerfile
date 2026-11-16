# UPM · Web (Angular production phục vụ bằng nginx). Build từ thư mục gốc repo: docker build -f web/Dockerfile -t upm-web .
FROM node:22-alpine AS build
WORKDIR /app
RUN npm install -g npm@11
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build -- --configuration production

FROM nginx:1.27-alpine AS runtime
COPY web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/web/browser /usr/share/nginx/html
EXPOSE 80
