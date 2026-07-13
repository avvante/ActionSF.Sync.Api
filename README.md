# ActionSF.Sync.Api

Webservice complementar para **atualização parcial on-line** de produtos, estoques e preços por região do aplicativo **ActionSF**.

Este projeto fica em pasta separada do repositório móvel (`c:\Aplicativos\ActionSF.Sync.Api`) e **não altera** o fluxo diário por arquivos TCP nem a transmissão de pedidos.

---

# Documentação de alterações — 13/07/2026

Documento gerado a pedido do usuário, descrevendo o trabalho realizado nesta data no ecossistema **ActionSF** (aplicativo móvel) e no novo projeto **ActionSF.Sync.Api** (webservice de atualização parcial).

---

## 1. Contexto e objetivo

Foi solicitada a criação de uma funcionalidade **complementar** à carga diária existente:

- Atualização parcial **on-line** de produtos, estoque e preços por região
- Acionada manualmente pelo vendedor no menu do aplicativo
- **Sem substituir** a transmissão TCP de pedidos nem a importação completa por arquivos JSON

Confirmado nesta data:

| Item | Decisão |
|------|---------|
| Aplicativo | **ActionSF** |
| Oracle | **11gR2** |
| `vendedorId` | `Representante.VENDEDOR_ID` |
| URL da API | `Param_Sistema.HOST` + `Param_Sistema.PORTA` (SQLite) |
| `COM_ESTOQUE` | `Sim` (padrão) |
| `EXIBIR_ESTOQUE` | `Sim` (padrão) |
| `CONTROLE_VFE` | `Nao` (padrão — `aplicarControleVfe=false`) |
| Webservice | Pasta **separada**: `c:\Aplicativos\ActionSF.Sync.Api` |

---

## 2. Novo projeto: ActionSF.Sync.Api

### 2.1 Localização

```
c:\Aplicativos\ActionSF.Sync.Api\
├── ActionSF.Sync.Api.sln
├── README.md
├── src\ActionSF.Sync.Api\
└── tests\ActionSF.Sync.Api.Tests\
```

Projeto **independente** do repositório `ActionSF`. Não altera o fluxo legado de comunicação.

### 2.2 Tecnologia

| Componente | Versão / detalhe |
|------------|------------------|
| Framework | ASP.NET Core 8 Web API |
| Banco servidor | Oracle 11gR2 via `Oracle.ManagedDataAccess.Core` |
| Autenticação | JWT Bearer |
| Logs | Serilog |
| Documentação API | Swagger (ambiente Development) |
| Compressão | Gzip / Brotli |
| Paginação | `ROW_NUMBER() OVER (ORDER BY ...)` — compatível Oracle 11g |

### 2.3 Endpoints

| Método | Rota | Descrição |
|--------|------|-----------|
| POST | `/api/v1/auth/token` | Autenticação; retorna token, `vendedorId`, `supervisorId` |
| GET | `/api/v1/sync/produtos` | Cadastro de produtos (paginado) |
| GET | `/api/v1/sync/estoques` | Estoque disponível (paginado) |
| GET | `/api/v1/sync/precos-regiao` | Preços por região (paginado) |
| POST | `/api/v1/sync/atualizacao-parcial` | Orquestração por entidade |

### 2.4 Consultas Oracle

As três consultas legadas foram incorporadas com **bind variables** (sem concatenação de SQL):

| Arquivo | Entidade |
|---------|----------|
| `Infrastructure/Oracle/Sql/Produtos.sql` | Produtos |
| `Infrastructure/Oracle/Sql/Estoques.sql` | Estoques |
| `Infrastructure/Oracle/Sql/PrecosRegiao.sql` | Preços por região |

**Ajuste documentado em `CONTROLE_VFE_ID`:** nas queries legadas o mesmo placeholder era usado como flag `'Sim'` e como ID numérico. Na API foram separados:

- `aplicarControleVfe` (bool → `Sim`/`Nao`)
- `controleVfeId` (long?, usado na subconsulta `ITEM_CONTROLE_VFE`)

### 2.5 Estrutura de código principal

| Pasta / arquivo | Responsabilidade |
|-----------------|------------------|
| `Controllers/ApiControllers.cs` | `AuthController`, `SyncController` |
| `Application/Services/SyncService.cs` | Orquestração e paginação |
| `Application/DTOs/` | Contratos JSON |
| `Infrastructure/Oracle/SyncRepository.cs` | Leitura Oracle + mapeamento |
| `Infrastructure/Oracle/OraclePaginationBuilder.cs` | Paginação 11gR2 |
| `Infrastructure/Security/AuthService.cs` | Login Oracle + JWT |
| `Middleware/ExceptionHandlingMiddleware.cs` | Erros sem exposição de detalhes internos |
| `Program.cs` | DI, JWT, Swagger, compressão |

### 2.6 Configuração (`appsettings.json`)

```json
"Oracle": { "ConnectionString": "...", "CommandTimeoutSeconds": 120 }
"Sync": { "DefaultPageSize": 1000, "MaxPageSize": 1000 }
"Jwt": { "Issuer", "Audience", "SigningKey", "ExpirationMinutes" }
"Auth": { "ValidateAgainstOracle": true }
```

Desenvolvimento: `appsettings.Development.json` permite login `dev`/`dev123` com `ValidateAgainstOracle=false`.

### 2.7 Execução

```powershell
cd c:\Aplicativos\ActionSF.Sync.Api\src\ActionSF.Sync.Api
dotnet run
```

Swagger: `/swagger` (Development).

### 2.8 Testes

- Projeto: `tests/ActionSF.Sync.Api.Tests`
- Testes: paginação `ROW_NUMBER`, conversão `Sim`/`Nao`
- Comando: `dotnet test` na pasta da solution

---

## 3. Alterações no ActionSF (aplicativo móvel)

### 3.1 Funcionalidade: atualização parcial on-line

Fluxo implementado **isolado** do `TransmissaoDadosViewModel` e da carga TCP.

```
Menu Principal
  → Atualizar produtos, estoque e preços
    → AtualizacaoParcialPage
      → Confirmação do vendedor
      → SyncParcialService.ExecutarAsync()
        1. Verifica internet
        2. Lê Param_Sistema, Config_Sistema, Representante
        3. POST /api/v1/auth/token
        4. Produtos (páginas, UPSERT transacional)
        5. Estoques (páginas, UPSERT transacional)
        6. Preços por região (páginas, UPSERT transacional)
        7. Resumo + Controle_Sync_Parcial
```

### 3.2 Arquivos criados

| Arquivo | Descrição |
|---------|-----------|
| `ActionSF/Classes/SyncParcial/SyncParcialDtos.cs` | DTOs da API |
| `ActionSF/Classes/SyncParcial/SyncParcialApiClient.cs` | Cliente HTTP, JWT, paginação |
| `ActionSF/Classes/SyncParcial/SyncParcialMapper.cs` | Mapeamento DTO → modelos SQLite |
| `ActionSF/Classes/SyncParcial/SyncParcialService.cs` | Orquestração, progresso, bloqueio simultâneo |
| `ActionSF/ViewModels/AtualizacaoParcialViewModel.cs` | ViewModel da tela |
| `ActionSF/Views/AtualizacaoParcialPage.xaml` | Interface |
| `ActionSF/Views/AtualizacaoParcialPage.xaml.cs` | Code-behind, cancelamento |
| `SharedDataBaseLib/Models/Controle_Sync_Parcial.cs` | Log da última sincronização parcial |

### 3.3 Arquivos alterados (escopo desta funcionalidade)

| Arquivo | Alteração |
|---------|-----------|
| `ActionSF/MainPage.xaml` | Botão "Atualizar produtos, estoque e preços" (nova linha no grid) |
| `ActionSF/ViewModels/MainPageViewModel.cs` | Rota `AtualizacaoParcialPage` |
| `SharedDataBaseLib/Data/WorkDataBase.cs` | UPSERT em lote, tabela `Controle_Sync_Parcial`, `EnsureControleSyncParcialTableAsync` |

### 3.4 Banco SQLite — UPSERT transacional

Métodos adicionados em `WorkDataBase`:

| Método | Tabela | Chave natural |
|--------|--------|---------------|
| `UpsertProdutosLoteAsync` | `Produto` | `CODIGOPRODUTO` |
| `UpsertProdutoEstoqueLoteAsync` | `Produto_Estoque` | `CODIGOPRODUTO` + `UNIDADE_EMPRESARIAL_ID` |
| `UpsertPrecoRegiaoLoteAsync` | `Preco_Regiao` | `UNIDADEEMPRESARIAL` + `CODIGOPRODUTO` + `CODIGOREGIAO` |

- Uma **transação por lote/página** confirmada
- Em erro, o lote não é gravado
- Registros locais **não retornados** pela API **permanecem** (sem `DELETE` total)

### 3.5 Tabela `Controle_Sync_Parcial`

| Coluna | Uso |
|--------|-----|
| `ENTIDADE` | `produtos`, `estoques`, `precosRegiao`, `geral` |
| `DATA_ULTIMA_TENTATIVA` | Última tentativa |
| `DATA_ULTIMA_CONCLUSAO` | Última conclusão com sucesso |
| `QTD_PROCESSADA` | Quantidade acumulada |
| `REQUEST_ID` | ID da requisição na API |
| `ERRO_AMIGAVEL` | Mensagem para o vendedor |
| `RESUMO` | Texto resumido |

Criação garantida em bancos já existentes via `EnsureControleSyncParcialTableAsync()`.

### 3.6 Parâmetros enviados à API

```csharp
VendedorId = representante.VENDEDOR_ID
SupervisorId = login.SupervisorId (token JWT)
ComEstoque = true
ExibirEstoque = true
PrecoOferta = true
AplicarControleVfe = false
PageSize = 1000
```

URL: `http://{Param_Sistema.HOST}:{Param_Sistema.PORTA}/`

Autenticação: `Config_Sistema.LOGINUSUARIO` / `PASSWORDUSUARIO`

---

## 4. Análises e correções discutidas nesta data

Além da implementação da sync parcial, foram analisados outros pontos solicitados pelo usuário:

### 4.1 Imagens na consulta de produtos (`InsertComBLOB`)

**Problema:** após alterações em `WorkDataBase`, imagens pararam de exibir.

**Causa:** `INSERT` com placeholders `?` e `Bind` com nomes `@dados`/`@codigo` (incompatível no sqlite-net).

**Correção aplicada pelo usuário:** restaurar `VALUES (@dados, @codigo)` no `InsertComBLOB`.

### 4.2 Erro de PDF (`inverteDataBanco`)

**Problema:** `IndexOutOfRangeException` ao gerar PDF na totalização do pedido.

**Causa:** `Global.inverteDataBanco` assume sempre 3 partes no `Split` de `DATAEMISSAO`.

**Solução recomendada (análise entregue):** usar `DateTime.TryParse` defensivo e normalizar `DATAEMISSAO` na gravação — **verificar se já aplicado** em `Global.cs`.

### 4.3 Frete ao reabrir pedido

Análise de causas entregue em conversa anterior (estado volátil, race em `OnAppearing`, etc.). Correções sugeridas foram implementadas pelo usuário em `BLL/Pedido_Venda.cs` e pages de condições/cliente.

---

## 5. O que NÃO foi alterado (por requisito)

- Fluxo TCP de carga completa (`cargajson`)
- Transmissão de pedidos (`transacao`)
- `Deletar_Linhas_Tabelas` na importação diária
- Estrutura geral de navegação (continua `NavigationPage`, sem Shell)
- Framework (.NET MAUI 8) e banco SQLite

---

## 6. Repositório ActionSF — outras alterações pendentes no Git

O `git status` do repositório `ActionSF` contém **outras modificações** além da sync parcial (trabalhos anteriores na mesma branch de desenvolvimento), por exemplo:

- `TransmissaoDadosViewModel.cs` — importação streaming, bulk insert
- `BLL/Pedido_Venda.cs` — frete, preços, itens
- `GerarPedidoPDF.cs`, PIX, pedidos emitidos/transmitidos
- Diversas views e view models de pedido de venda

Essas alterações **não fazem parte exclusiva** do escopo “atualização parcial on-line”, mas coexistem no working tree atual.

**Arquivos novos/alterados diretamente ligados à sync parcial de 13/07/2026:**

```
?? ActionSF/Classes/SyncParcial/
?? ActionSF/ViewModels/AtualizacaoParcialViewModel.cs
?? ActionSF/Views/AtualizacaoParcialPage.xaml
?? ActionSF/Views/AtualizacaoParcialPage.xaml.cs
?? SharedDataBaseLib/Models/Controle_Sync_Parcial.cs
 M ActionSF/MainPage.xaml
 M ActionSF/ViewModels/MainPageViewModel.cs
 M SharedDataBaseLib/Data/WorkDataBase.cs
```

---

## 7. Plano de testes sugerido

### Webservice (ActionSF.Sync.Api)

1. Login com usuário Oracle válido
2. GET produtos página 1 com `pageSize=1000`
3. Validar `totalItems`, `hasNextPage`, ordenação estável
4. Estoques com `exibirEstoque=true`
5. Preços com `precoOferta=true`
6. Token expirado → HTTP 401
7. `vendedorId` de outro usuário → HTTP 403

### Aplicativo (ActionSF)

1. Menu → Atualizar produtos, estoque e preços
2. Sem internet → mensagem amigável
3. Sync completa → produtos visíveis na consulta/catálogo
4. Alterar estoque no Oracle → nova sync → valor atualizado localmente
5. Repetir sync → sem duplicatas (UPSERT)
6. Cancelar no meio → lote atual não gravado
7. Carga diária TCP → continua funcionando
8. Transmitir pedido → continua funcionando

---

## 8. Pendências / observações

| Item | Situação |
|------|----------|
| `ProcedureDataTransfer` | Referenciado em `TransmissaoDadosViewModel`; usuário indicou pasta `Classes`, mas arquivo não encontrado no workspace atual |
| `HOST`/`PORTA` de `Param_Sistema` | Usados também para SMTP (`EnviarMailPedido`); se API usar host/porta diferentes, pode ser necessário campo dedicado no futuro |
| Sync incremental por data | Não implementada — queries Oracle sem campo de auditoria confiável |
| Commit Git | Alterações ainda não commitadas (documentação apenas) |

---

## 9. Referências rápidas

| Recurso | Caminho |
|---------|---------|
| Documentação ActionSF | `c:\Aplicativos\ActionSF\docs\ALTERACOES_2026-07-13.md` |
| README ActionSF | `c:\Aplicativos\ActionSF\README.md` |
| Cliente sync no app | `ActionSF/Classes/SyncParcial/` |
| Tela sync parcial | `ActionSF/Views/AtualizacaoParcialPage.xaml` |

---

*Documento elaborado em 13/07/2026.*
