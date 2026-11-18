# UPM · Web (Angular production phục vụ bằng nginx). Build từ thư mục gốc repo: docker build -f web/Dockerfile -t upm-web .
FROM node:22-alpine AS build
WORKDIR /app
RUN npm install -g npm@11
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build -- --configuration production

FROM nginx:1.27-alpine AS runtime
# Giới hạn tải tệp (Phần 15.4): template + script khởi động đọc Files__GioiHanToiDaMB (mặc định 100 MB).
COPY web/nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY web/nginx/10-gioi-han-tai-len.sh /docker-entrypoint.d/10-gioi-han-tai-len.sh
RUN chmod +x /docker-entrypoint.d/10-gioi-han-tai-len.sh
COPY --from=build /app/dist/web/browser /usr/share/nginx/html
EXPOSE 80
