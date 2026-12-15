# bks-motor-sdk

**O Bks.Engine padroniza o fluxo transacional de APIs e serviços sobre banco relacional, falando com o banco
só por stored procedure.** É uma biblioteca .NET 10 que a aplicação referencia, e não um serviço: não tem host
nem ponto de entrada. Esta é a versão `1.0.0`, sobre PostgreSQL.

## Onde está cada coisa

| Para | Leia |
|---|---|
| usar o motor | `app/dotnet/README.md` |
| investigar uma falha pelo código de erro, pelo trace ou pela chave | `app/dotnet/DEBUG.md` |
| entender as regras que o código garante | `app/dotnet/ARCHITECTURE.md` |
| ver o que entrou na versão | `app/dotnet/CHANGELOG.md` |
| instalar o esquema do banco | `app/sql/README.md` e os scripts de `app/sql/postgresql/` |
| testar à mão | `app/dotnet/samples/Bks.Engine.Sample.Api/README.md` |
| ver a arquitetura em diagrama | `outputs/ARCH-bks-motor-sdk.md` e `outputs/arquitetura/` |
| aprender a usar, módulo a módulo | `outputs/treinamento/index.html` |
| apresentar o motor | `outputs/apresentacoes/` |

## Rodar

Os testes sobem um PostgreSQL 18 pelo Testcontainers, então o Docker precisa estar no ar:

```bash
cd app/dotnet
dotnet build
dotnet test
```
