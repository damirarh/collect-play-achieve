FROM debian:trixie-slim

ARG DOTNET_CHANNEL
ARG NODE_VERSION
ARG PNPM_VERSION
ARG ASPIRE_VERSION
ARG TARGETARCH

USER root

RUN apt-get update -qq && apt-get install -y --no-install-recommends \
    ca-certificates curl xz-utils libatomic1 libicu-dev libssl-dev libgssapi-krb5-2 zlib1g \
    fonts-freefont-ttf fonts-ipafont-gothic fonts-liberation fonts-noto-color-emoji \
    fonts-tlwg-loma-otf fonts-unifont fonts-wqy-zenhei xfonts-scalable xvfb \
    libasound2t64 libatk-bridge2.0-0t64 libatk1.0-0t64 libatspi2.0-0t64 libcairo2 \
    libcups2t64 libdbus-1-3 libdrm2 libfontconfig1 libfreetype6 libgbm1 libglib2.0-0t64 \
    libnspr4 libnss3 libpango-1.0-0 libx11-6 libxcb1 libxcomposite1 libxdamage1 \
    libxext6 libxfixes3 libxkbcommon0 libxrandr2 \
    && apt-get clean

COPY install.sh /usr/local/share/collect-play-achieve/install.sh
RUN bash /usr/local/share/collect-play-achieve/install.sh \
    "$DOTNET_CHANNEL" "$NODE_VERSION" "$PNPM_VERSION" "$ASPIRE_VERSION" "$TARGETARCH"

COPY environment.sh /etc/profile.d/collect-play-achieve-cpa.sh
