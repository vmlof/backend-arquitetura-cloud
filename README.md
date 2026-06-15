# GestaoRH BFF

Backend for Frontend em **ASP.NET Core / C#** para a arquitetura distribuida do PJBL.

Este projeto atua como a camada intermediaria oficial entre o microfrontend e os servicos de backend. Ele centraliza contratos HTTP voltados ao frontend, agrega respostas e isola os clientes das mudancas internas dos microservicos.

## Papel do projeto na arquitetura

O BFF e o unico backend consumido pelo frontend. Ele concentra:

- agregacao de dados para a tela principal
- proxy de chamadas de `people`
- proxy de chamadas de `documents`
- integracao com Azure Function
- adaptacao de contratos entre frontend e microservicos

## Endpoints BFF

Os endpoints abaixo ficam expostos sem o prefixo `/api`, porque esse e o formato esperado pelo microfrontend:

| Metodo | Rota | Objetivo |
|---|---|---|
| GET | `/aggregated-data` | Agrega dados de pessoas, documentos e function |
| GET | `/people` | Lista pessoas para o frontend |
| GET | `/people/{id}` | Detalhe de pessoa |
| POST | `/people` | Proxy de criacao |
| PUT | `/people/{id}` | Proxy de atualizacao |
| DELETE | `/people/{id}` | Proxy de exclusao |
| GET | `/documents` | Lista documentos para o frontend |
| GET | `/documents/{id}` | Detalhe de documento |
| POST | `/documents` | Proxy de criacao |
| PUT | `/documents/{id}` | Proxy de atualizacao |
| DELETE | `/documents/{id}` | Proxy de exclusao |

## Estado atual da integracao

Neste momento, o BFF opera com dois downstreams reais e um mock controlado por configuracao:

- `people`
  - integrado ao Microservico 2 real
  - servico externo em Azure SQL
- `documents`
  - integrado ao Microservico 1 real
  - servico externo em MongoDB Atlas
- `function`
  - cliente ja preparado no codigo do BFF
  - mock mantido ativo por padrao na `main`
  - integracao real depende de rodar/publicar a Azure Function

Isso significa que o endpoint `GET /aggregated-data` hoje compoe:

- `people` real
- `documents` real
- `function` mock

## Configuracao atual

Configuracao atual em [appsettings.json](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/appsettings.json:1):

```json
"DownstreamServices": {
  "UseMocks": false,
  "UsePeopleMocks": false,
  "UseDocumentsMocks": false,
  "UseFunctionMocks": true,
  "PeopleBaseUrl": "http://localhost:5096/api/people/",
  "DocumentsBaseUrl": "http://localhost:5102/api/documents/",
  "FunctionBaseUrl": "http://localhost:7071/",
  "FunctionSummaryPath": "api/enrichment-summary"
}
```

### Significado da configuracao

- `UseMocks = false`
  - desliga o modo totalmente mockado
- `UsePeopleMocks = false`
  - faz o BFF consumir o microservico real de `people`
- `UseDocumentsMocks = false`
  - faz o BFF consumir o microservico real de `documents`
- `UseFunctionMocks = true`
  - mantem a Azure Function em mock por padrao na `main`

## Downstreams integrados

### Microservico 1 - Documents

- tecnologia: ASP.NET Core
- banco: MongoDB Atlas
- URL esperada no BFF:
  - `http://localhost:5102/api/documents/`

### Microservico 2 - People

- tecnologia: ASP.NET Core
- banco: Azure SQL Database
- URL esperada no BFF:
  - `http://localhost:5096/api/people/`

### Azure Function - Enrichment Summary

- tecnologia: Azure Functions .NET 8 isolated
- rota esperada no BFF, quando for ativada:
  - `http://localhost:7071/api/enrichment-summary`

URL de publicacao criada no Azure:

- `https://func-pjbl-arquitetura-dpeye5c5cyd9gthe.centralus-01.azurewebsites.net`

Quando a Function for publicada e validada, a URL local pode ser trocada pela URL publicada e `UseFunctionMocks` pode ser alterado para `false`.

## Estrutura arquitetural relevante

```text
src
|-- API
|   |-- Controllers
|   |   |-- AggregatedDataController.cs
|   |   |-- PeopleController.cs
|   |   `-- DocumentsBffController.cs
|-- Application
|   |-- Common
|   |   `-- Interfaces
|   `-- Features
|       `-- Bff
|           |-- AggregatedData
|           |-- People
|           `-- Documents
|-- Infrastructure
|   |-- Clients
|   |   |-- PeopleBffClient.cs
|   |   |-- DocumentsBffClient.cs
|   |   `-- FunctionBffClient.cs
|   `-- Configuration
|       `-- DownstreamServicesOptions.cs
```

## Padroes aplicados

- Clean Architecture
  - `API`
  - `Application`
  - `Infrastructure`
  - `Domain`
- Vertical Slice
  - slices separados para agregacao, people e documents
- BFF
  - endpoints orientados ao frontend
  - composicao de respostas
  - proxy para servicos downstream

## Como rodar localmente

### Pre-requisitos

- .NET SDK 9
- Microservico `Documents` rodando
- Microservico `People` rodando
- Azure Function rodando localmente em `http://localhost:7071/` se quiser desativar o mock

### Execucao

```bash
dotnet restore
dotnet run
```

Documentacao da API:

- Swagger UI: `http://localhost:8080/swagger`
- Swagger JSON: `http://localhost:8080/swagger/v1/swagger.json`

Se voce executar pelo perfil HTTPS do Visual Studio ou alterar a porta no `launchSettings`, ajuste apenas o host/porta e mantenha o caminho `/swagger`.

## Docker Hub

Este repositorio possui `Dockerfile` e workflow de publicacao automatica no Docker Hub via GitHub Actions, evitando a necessidade de build local com Docker Desktop.

### Imagem esperada

- `deboanalagoa/pjbl-bff`

### Secrets necessarios no GitHub

Configurar no repositorio GitHub:

- `DOCKERHUB_USERNAME`
- `DOCKERHUB_TOKEN`

O `DOCKERHUB_TOKEN` deve ser um access token do Docker Hub com permissao de leitura e escrita no repositorio da imagem.

### Como publicar

1. abrir o repositorio no GitHub
2. ir em `Settings > Secrets and variables > Actions`
3. cadastrar `DOCKERHUB_USERNAME` e `DOCKERHUB_TOKEN`
4. ir em `Actions`
5. executar manualmente o workflow `Publish BFF Image`

Quando o workflow terminar com sucesso, a imagem fica publicada no Docker Hub com tags como:

- `latest`
- `sha-<hash>`

## Fluxo atual da solucao

1. o frontend chama o BFF
2. o BFF consulta `people` no microservico SQL
3. o BFF consulta `documents` no microservico Mongo
4. o BFF usa a Azure Function mock por padrao
5. o frontend recebe um contrato unificado

## Observacoes importantes para a entrega

- Este projeto representa o **BFF** da solucao.
- O frontend continua sem falar diretamente com microservicos.
- O contrato de `documents` no BFF foi ajustado para `id` string, por causa do MongoDB.
- O contrato de `people` continua com `id` inteiro, conforme o microservico SQL.
- A integracao da Azure Function esta pronta no codigo do BFF.
- Na `main`, a Function continua mockada por padrao ate a validacao em runtime.
- O API Gateway nao possui artefatos versionados neste repositorio; sua configuracao fica externa ao codigo do BFF.

## Alunos

- Paulo César Muchalski
- Paulo Vitor
- Giulia Casteluci
- Juliano
- Gabriela Otte
