FROM node:22-slim

WORKDIR /app

COPY package.json ./
COPY src ./src
COPY public ./public
COPY safeguard-bot ./safeguard-bot

ENV PORT=7860
ENV NODE_ENV=production

RUN chown -R 1000:1000 /app
USER 1000

EXPOSE 7860

CMD ["node", "src/server.mjs"]
