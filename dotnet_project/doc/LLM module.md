# LLM module

- Use a LiteLLM proxy to decouple and log.(use docker compose for deployment when developing)

   - add retry, circuit breaker mechanism

   - enable `litellm_content_filter` to block or detect requests containing harmful, illegal, or dangerous content

- Integrate langfuse with LiteLLM proxy using OpenTelemetry protocol