# real-time-project

A .NET 9 real-time event streaming application using **Amazon MSK (Kafka)** deployed on **AWS ECS Fargate**.

## Architecture

```
[Producer API] ──► [MSK Kafka: sample-events topic] ──► [Consumer API]
     │                                                         │
     └── Port 8080                                    Port 8080
         /producer/swagger                            /consumer/swagger
```

## Projects

| Project | Port | Description |
|---|---|---|
| `ProducerApi` | 8080 | Publishes events to Kafka |
| `ConsumerApi` | 8081 (local) / 8080 (ECS) | Consumes events from Kafka |

---

## Run Locally (Docker Compose)

### Prerequisites
- Docker Desktop installed and running
- .NET 9 SDK (optional — only needed if running without Docker)

### Start everything
```bash
docker-compose up --build
```

This starts:
- Local Kafka (Redpanda) on port 9092
- Producer API on http://localhost:8080
- Consumer API on http://localhost:8081

### Test the flow

**1. Open Producer Swagger:**
```
http://localhost:8080/swagger
```

**2. Publish an event via POST /producer/events/publish:**
```json
{
  "eventType": "OrderCreated",
  "payload": "{ \"orderId\": \"123\", \"amount\": 99.99 }"
}
```

**3. Open Consumer Swagger and check received events:**
```
http://localhost:8081/swagger
GET /consumer/events
```

### Stop everything
```bash
docker-compose down
```

---

## Deploy to AWS (ECS + MSK)

### Prerequisites
1. Terraform infra deployed (ECS cluster + MSK cluster running)
2. ECR repos created:
   - `producer-api`
   - `consumer-api`
3. MSK bootstrap endpoint stored in Secrets Manager as:
   - `ngemapi/dev/producer-ReWBpw` → MSK bootstrap servers string

### Step 1 — Create ECR repos
```bash
aws ecr create-repository --repository-name producer-api --region us-east-1 --profile source
aws ecr create-repository --repository-name consumer-api --region us-east-1 --profile source
```

### Step 2 — Build and push images manually (first time)
```bash
# Login to ECR
aws ecr get-login-password --region us-east-1 --profile source | \
  docker login --username AWS --password-stdin 699300400344.dkr.ecr.us-east-1.amazonaws.com

# Build + push Producer
cd ProducerApi
docker build -t 699300400344.dkr.ecr.us-east-1.amazonaws.com/producer-api:latest .
docker push 699300400344.dkr.ecr.us-east-1.amazonaws.com/producer-api:latest
cd ..

# Build + push Consumer
cd ConsumerApi
docker build -t 699300400344.dkr.ecr.us-east-1.amazonaws.com/consumer-api:latest .
docker push 699300400344.dkr.ecr.us-east-1.amazonaws.com/consumer-api:latest
cd ..
```

### Step 3 — Store MSK endpoint in Secrets Manager
```bash
# Get MSK bootstrap brokers
aws kafka get-bootstrap-brokers \
  --cluster-arn YOUR_MSK_CLUSTER_ARN \
  --region us-west-2 --profile sandbox

# Store in Secrets Manager (DEV account)
aws secretsmanager create-secret \
  --name "ngemapi/dev/producer-ReWBpw" \
  --secret-string '{"NGEM_MSK_ENDPOINT_DEV":"YOUR_BOOTSTRAP_BROKERS"}' \
  --region us-east-1 --profile dev
```

### Step 4 — Push to GitHub to trigger pipeline
```bash
git add .
git commit -m "Initial application code"
git push origin main
```
CodePipeline auto-triggers → CodeBuild builds + pushes images → ECS deploys.

---

## API Endpoints

### Producer API
| Method | Path | Description |
|---|---|---|
| POST | `/producer/events/publish` | Publish event to Kafka |
| GET | `/producer/events/status` | Health check |
| GET | `/swagger` | Swagger UI |
| GET | `/health` | ALB health check |

### Consumer API
| Method | Path | Description |
|---|---|---|
| GET | `/consumer/events` | Get last 100 received events |
| GET | `/consumer/status` | Health check |
| GET | `/swagger` | Swagger UI |
| GET | `/health` | ALB health check |

---

## Environment Variables (ECS)

These are injected automatically by ECS task definition via Secrets Manager:

| Variable | Description |
|---|---|
| `NGEM_MSK_ENDPOINT_DEV` | MSK Kafka bootstrap servers |
| `Kafka__BootstrapServers` | Overrides MSK endpoint if set directly |
| `Kafka__Topic` | Kafka topic name (default: sample-events) |
| `Kafka__GroupId` | Consumer group ID |
