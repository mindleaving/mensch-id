FROM mcr.microsoft.com/devcontainers/dotnet:2-10.0-noble

# mongosh from MongoDB's official apt repository (matches the mongo:8.0 server)
RUN curl -fsSL https://pgp.mongodb.com/server-8.0.asc \
        | gpg --dearmor -o /usr/share/keyrings/mongodb-server-8.0.gpg \
    && . /etc/os-release \
    && echo "deb [ arch=amd64,arm64 signed-by=/usr/share/keyrings/mongodb-server-8.0.gpg ] https://repo.mongodb.org/apt/ubuntu ${VERSION_CODENAME}/mongodb-org/8.0 multiverse" \
        > /etc/apt/sources.list.d/mongodb-org-8.0.list \
    && apt-get update \
    && apt-get install -y --no-install-recommends mongodb-mongosh \
    && rm -rf /var/lib/apt/lists/*

# Full Python standard library (the base image only has python3-minimal, which lacks json), plus small CLI helpers
RUN apt-get update \
    && apt-get install -y --no-install-recommends python3 python-is-python3 file libxml2-utils \
    && rm -rf /var/lib/apt/lists/*
