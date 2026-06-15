# Contexto Atual do BFF

Este arquivo registra o estado real do repositorio `backend-arquitetura-cloud` para a entrega do PJBL, considerando apenas o que esta implementado, configurado e relevante para demonstracao.

## Papel deste repositorio na arquitetura

Este repositorio representa o **BFF (Backend for Frontend)** da solucao.

Ele e a unica API consumida pelo microfrontend e tem quatro responsabilidades centrais:

- expor endpoints orientados ao frontend
- agregar dados de servicos externos
- fazer proxy de CRUD para os dominios distribuidos
- isolar o frontend das URLs e contratos internos dos microservicos

O frontend **nao deve** chamar microservicos diretamente.

## Stack e abordagem arquitetural

- ASP.NET Core / C#
- Clean Architecture
- Vertical Slice
- MediatR
- HttpClient para integracao com downstreams
- Swagger para documentacao

O enunciado citava Node.js como sugestao, mas o BFF foi mantido em C# porque a base do projeto ja estava nessa stack e o padrao BFF nao depende da linguagem.

## Endpoints expostos pelo BFF

Os endpoints voltados ao microfrontend ficam sem prefixo `/api`, porque esse foi o contrato adotado no frontend.

### Endpoint agregado

- `GET /aggregated-data`

Esse endpoint consulta:

- o dominio `people`
- o dominio `documents`
- a Azure Function de enrichment summary

e devolve um unico JSON para a shell.

### Endpoints de people

- `GET /people`
- `GET /people/{id}`
- `POST /people`
- `PUT /people/{id}`
- `DELETE /people/{id}`

### Endpoints de documents

- `GET /documents`
- `GET /documents/{id}`
- `POST /documents`
- `PUT /documents/{id}`
- `DELETE /documents/{id}`

## Integracoes implementadas

### 1. Microservico 1 - Documents

Integracao real com o microservico MongoDB.

- dominio: `Documents`
- banco do microservico: MongoDB Atlas
- base URL esperada no BFF:
  - `http://localhost:5102/api/documents/`

O BFF foi ajustado para trabalhar com `id` de documento como `string`, acompanhando o contrato do MongoDB.

### 2. Microservico 2 - People

Integracao real com o microservico Azure SQL.

- dominio: `People`
- banco do microservico: Azure SQL Database
- base URL esperada no BFF:
  - `http://localhost:5096/api/people/`

No BFF, os contratos de `people` permanecem com `id` inteiro.

### 3. Azure Function

Integracao preparada no codigo para a Function de enriquecimento.

- rota esperada:
  - `GET /api/enrichment-summary`
- query params:
  - `peopleCount`
  - `documentsCount`

URL local esperada:

- `http://localhost:7071/api/enrichment-summary`

URL publicada informada no projeto:

- `https://func-pjbl-arquitetura-dpeye5c5cyd9gthe.centralus-01.azurewebsites.net`

## Estado atual de funcionamento

Estado padrao da `main` no BFF:

- `people`: integracao real com microservico SQL
- `documents`: integracao real com microservico MongoDB
- `function`: cliente real implementado, mas mock ativado por padrao

Isso significa que o `GET /aggregated-data` hoje roda assim, por configuracao padrao:

- people real
- documents real
- function mock

## Configuracao atual no appsettings

Arquivo principal:

- [appsettings.json](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/appsettings.json:1)

Configuracao atual relevante:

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

### Significado pratico

- `UseMocks = false`
  - desliga o modo totalmente mockado
- `UsePeopleMocks = false`
  - usa o microservico real de `people`
- `UseDocumentsMocks = false`
  - usa o microservico real de `documents`
- `UseFunctionMocks = true`
  - mantem a Function mockada na `main`

Para uma demonstracao parcial apenas com frontend + BFF + Mongo, pode ser util alterar temporariamente `UsePeopleMocks` para `true`. Isso e um ajuste de execucao local, nao o estado padrao do repositorio.

## Documentacao da API

O BFF usa Swagger.

Em desenvolvimento, a documentacao fica em:

- `http://localhost:8080/swagger`
- `http://localhost:8080/swagger/v1/swagger.json`

O middleware de autenticacao foi alinhado para liberar a rota do Swagger sem exigir token.

## Porta e execucao local

Arquivo de perfil:

- [Properties/launchSettings.json](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/Properties/launchSettings.json:1)

Portas locais configuradas:

- HTTP: `http://localhost:8080`
- HTTPS: `https://localhost:8081`

Comando de execucao local:

```bash
dotnet run
```

## Estrutura relevante do BFF

```text
src
|-- API
|   |-- Controllers
|   |   |-- AggregatedDataController.cs
|   |   |-- PeopleController.cs
|   |   `-- DocumentsBffController.cs
|   `-- Middlewares
|       `-- Auth.cs
|-- Application
|   |-- Common
|   |   `-- Interfaces
|   |       |-- IBffPeopleClient.cs
|   |       |-- IBffDocumentsClient.cs
|   |       `-- IBffFunctionClient.cs
|   `-- Features
|       `-- Bff
|           |-- AggregatedData
|           |-- People
|           |-- Documents
|           `-- Common
|-- Infrastructure
|   |-- Clients
|   |   |-- PeopleBffClient.cs
|   |   |-- DocumentsBffClient.cs
|   |   `-- FunctionBffClient.cs
|   `-- Configuration
|       `-- DownstreamServicesOptions.cs
```

## O que foi ajustado especificamente neste BFF

- criacao dos endpoints publicos esperados pelo microfrontend
- implementacao do endpoint agregado `GET /aggregated-data`
- criacao dos clients `PeopleBffClient`, `DocumentsBffClient` e `FunctionBffClient`
- separacao por feature dentro de `Application/Features/Bff`
- adequacao do contrato de `documents` para `id` string
- configuracao de CORS para desenvolvimento local do frontend
- troca da interface de documentacao de Scalar para Swagger
- ajuste do middleware `Auth` para liberar Swagger
- inclusao de workflow para publicacao de imagem Docker no Docker Hub via GitHub Actions

## Docker Hub e containerizacao

Este repositorio possui:

- `Dockerfile`
- `.dockerignore`
- workflow GitHub Actions para build e push da imagem no Docker Hub

Arquivo do workflow:

- [.github/workflows/docker-bff.yml](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/.github/workflows/docker-bff.yml:1)

Imagem esperada:

- `deboanalagoa/pjbl-bff`

Secrets necessarios no GitHub:

- `DOCKERHUB_USERNAME`
- `DOCKERHUB_TOKEN`

Esse fluxo foi preparado para evitar dependencia de Docker Desktop local apenas para publicar a imagem.

## Validacao realizada neste repositorio

Validacoes ja executadas:

- `dotnet restore`
- `dotnet build`
- `dotnet test UnitTests\GestaoRH.UnitTests.csproj`
- `dotnet test ArchitectureTests\GestaoRH.ArchitectureTests.csproj`

Status:

- build do BFF aprovado
- testes unitarios aprovados
- testes de arquitetura aprovados

## Relacao com o microfrontend

O frontend foi preparado para consumir exclusivamente o BFF com:

- `VITE_USE_MOCKS=false`
- `VITE_BFF_BASE_URL=http://localhost:8080`

Fluxo esperado:

- shell e remotes chamam o BFF
- BFF chama os microservicos
- BFF chama a Function ou mock da Function
- frontend recebe os contratos prontos

## O que este repositorio entrega hoje para o PJBL

Este repositorio ja atende a parte central do item 2 da atividade:

- BFF implementado em C#
- agregacao de dados
- proxy CRUD para `people` e `documents`
- integracao com microservico MongoDB
- integracao com microservico Azure SQL
- area preparada para Azure Function
- Swagger documentado
- estrutura alinhada a Clean Architecture e Vertical Slice
- containerizacao preparada

## O que ainda depende de fora deste repositorio

Os pontos abaixo nao estao versionados aqui ou dependem de ambiente externo:

- runtime real da Azure Function em execucao
- configuracao efetiva do API Gateway
- publicacao das imagens dos outros microservicos
- deploy do frontend

## Arquivos principais para retomada rapida

- [src/API/Program.cs](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/src/API/Program.cs:1)
- [src/API/Controllers/AggregatedDataController.cs](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/src/API/Controllers/AggregatedDataController.cs:1)
- [src/API/Controllers/PeopleController.cs](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/src/API/Controllers/PeopleController.cs:1)
- [src/API/Controllers/DocumentsBffController.cs](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/src/API/Controllers/DocumentsBffController.cs:1)
- [src/Infrastructure/Clients/PeopleBffClient.cs](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/src/Infrastructure/Clients/PeopleBffClient.cs:1)
- [src/Infrastructure/Clients/DocumentsBffClient.cs](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/src/Infrastructure/Clients/DocumentsBffClient.cs:1)
- [src/Infrastructure/Clients/FunctionBffClient.cs](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/src/Infrastructure/Clients/FunctionBffClient.cs:1)
- [src/Infrastructure/Configuration/DownstreamServicesOptions.cs](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/src/Infrastructure/Configuration/DownstreamServicesOptions.cs:1)
- [appsettings.json](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/appsettings.json:1)
- [README.md](/C:/Users/pcesa/OneDrive/PUC-%20BES/6%20Semestre/Arquitetura/backend-arquitetura-cloud/README.md:1)
