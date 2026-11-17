# Synthetic Sample Service

A tiny Node.js HTTP service used for the Copilot plugin demonstration. It uses only Node.js built-ins.

## Run

```sh
node src/server.js
```

The server listens on port `3000` by default. Set `PORT` to use a different local port.

## Test

```sh
node --test
```

## Demo task

Ask the `sample-service-helper` agent to add a `GET /health` endpoint that returns HTTP 200 and JSON `{ "status": "ok" }`. Keep the existing root route unchanged and add a focused test.
