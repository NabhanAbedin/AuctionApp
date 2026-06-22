FROM node:22-alpine AS build
WORKDIR /app

ARG VITE_AUTH_URL
ARG VITE_FINANCES_URL
ARG VITE_CATALOG_URL
ARG VITE_AUCTIONS_HUB_URL
ENV VITE_AUTH_URL=$VITE_AUTH_URL \
    VITE_FINANCES_URL=$VITE_FINANCES_URL \
    VITE_CATALOG_URL=$VITE_CATALOG_URL \
    VITE_AUCTIONS_HUB_URL=$VITE_AUCTIONS_HUB_URL

COPY package*.json ./
RUN npm ci

COPY . .
RUN npm run build

FROM nginx:alpine AS runtime

COPY nginx.frontend.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]