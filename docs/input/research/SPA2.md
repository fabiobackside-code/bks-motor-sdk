# SPA2.dll — Framework de Transações Bancárias

**Versão:** 3.0.0  
**Empresa:** BANPARA (Banco do Estado do Pará)  
**Tipo:** ActiveX OLE DLL (COM)  
**Tecnologia:** Visual Basic 6 / RDO / SQL Server  

---

## Visão Geral

SPA2.dll é um framework de processamento de transações bancárias desenvolvido para a rede de terminais e caixas automáticos do BANPARA. Gerencia o ciclo completo de transações financeiras: conexão com banco de dados, controle de sessões de operadores, execução de operações via stored procedures, recuperação automática de falhas e comunicação inter-agências via TCP/IP.

---

## Arquitetura

### Modelo de Objetos (Hierarquia)

```
SPATopo (Raiz)
└── spaDependencias → spaDependencia (Agência/Posto)
    └── spaOperadores → spaOperador (Sessão do Operador)
        └── spaTransacoes → spaTransacao (Operação Bancária)
            └── spaParametros → spaParametro (Parâmetros da Stored Procedure)
```

Cada nível encapsula responsabilidades bem definidas e referencia o nível pai para acesso à conexão de banco de dados e configurações globais.

---

## Classes Principais

### `SPATopo` — Raiz do Framework

Ponto de entrada único. Instância global `gSPA` gerencia todo o ecossistema SPA.

**Responsabilidades:**
- Criação e gerenciamento de dependências (agências/postos)
- Coleção global de erros (`spaErros`)
- Coleção global de transações (`spaTransacoes`)
- Configurações de localização (formato de data, separadores)
- Timers de recuperação e sentinela automáticos
- Referências para DLLs de extensão (SPAExtra, SPACred, SPARVA)

**Propriedades relevantes:**

| Propriedade | Tipo | Descrição |
|---|---|---|
| `spaDependencias` | Collection | Agências/postos registrados |
| `spaErros` | spaErros | Coleção global de erros |
| `Versao` | String | Versão do framework |
| `FormatoData` | String | Formato de data (ex: `dd/mm/yyyy`) |
| `SeparadorDecimal` | String | Separador decimal |
| `AutoRecuperacao` | Boolean | Habilita reconexão automática |
| `DispararErroNasExcecoes` | Boolean | Modo de disparo de erros VB |
| `DllExtensaoDefault` | Object | Referência à SPAExtra.dll |
| `DllExtensaoCred` | Object | Referência à SPACred.dll |
| `DllExtensaoRVA` | Object | Referência à SPARVA.dll |

**Timers internos:**
- **Recuperador:** 5 segundos — verifica conectividade com banco de dados
- **Sentinela:** 180 segundos — verifica se operadores remotos estão prontos

---

### `spaDependencia` — Agência/Posto Bancário

Representa um posto de trabalho em uma agência específica.

**Propriedades relevantes:**

| Propriedade | Tipo | Descrição |
|---|---|---|
| `Agencia` | Long | Código da agência |
| `Posto` | Long | Código do posto |
| `DataContabil` | Date | Data contábil corrente |
| `DataContabilAnterior` | Date | Dia útil anterior |
| `DataContabilPosterior` | Date | Próximo dia útil |
| `SQLDSN` | String | DSN ODBC |
| `SQLStrConexao` | String | String de conexão RDO |
| `ConexaoDB` | rdoConnection | Conexão ativa |
| `Operadores` | spaOperadores | Operadores logados neste posto |

**Métodos relevantes:**

| Método | Descrição |
|---|---|
| `Iniciar()` | Conecta ao banco e carrega configurações |
| `Login(usuario, senha, codigo, canal)` | Cria e retorna um `spaOperador` |
| `AlteraData()` | Troca data contábil (fechamento de dia) |
| `Recuperacao()` | Reconecta ao banco e recupera operadores |

---

### `spaOperador` — Sessão do Operador

Representa a sessão ativa de um usuário. Centraliza o controle transacional.

**Propriedades relevantes:**

| Propriedade | Tipo | Descrição |
|---|---|---|
| `Codigo` | Long | Código do operador |
| `Canal` | Long | Número do terminal/canal |
| `DataOperacao` | Date | Data de trabalho corrente |
| `Pronto` | Boolean | Operador conectado e habilitado |
| `ConexaoDB` | rdoConnection | Conexão herdada da dependência |
| `UltimoNSUok` | Long | Último NSU confirmado com sucesso |

**Métodos do ciclo transacional:**

| Método | Descrição |
|---|---|
| `IniciarTransacao(codigo, chave)` | Inicia nova transação |
| `ValidarTransacao()` | Pré-validação (chama SP de validação) |
| `ExecutarTransacao()` | Executa a operação (chama SP principal) |
| `ConfirmarTransacao()` | Commit — persiste no banco |
| `CancelarTransacao()` | Rollback — desfaz a operação |
| `EstornarTransacao()` | Estorno de operação já confirmada |
| `LimparTransacao()` | Limpa coleção de transações |

**Métodos de comunicação remota:**

| Método | Descrição |
|---|---|
| `HabilitarClienteRemoto()` | Habilita envio inter-agências via TCP/IP |
| `HabilitarServidorRemoto()` | Habilita recepção de transações remotas |
| `ExecutorRemoto()` | Processa transações recebidas remotamente |

---

### `spaTransacao` — Operação Bancária

Representa uma operação bancária única. Mapeia diretamente para uma stored procedure no banco.

**Enumeração `eSituacaoDaTransacao`:**

| Valor | Constante | Descrição |
|---|---|---|
| -1 | `ErroConfiguracao` | Erro na configuração |
| 0 | `Iniciada` | Inicializada, não executada |
| 1 | `Executada` | Executada com sucesso |
| 2 | `Confirmada` | Confirmada/commitada |
| 9 | `Cancelada` | Cancelada/revertida |

**Propriedades relevantes:**

| Propriedade | Tipo | Descrição |
|---|---|---|
| `Codigo` | Long | Código interno SPA da transação |
| `Descricao` | String | Descrição da operação |
| `SP` | String | Nome da stored procedure |
| `spaParametros` | spaParametros | Parâmetros para a SP |
| `Situacao` | eSituacaoDaTransacao | Estado atual |
| `NSU` | Long | Número Sequencial Único |
| `NSUGrupo` | Long | NSU do grupo de transações |
| `Autenticacao` | String | Código de autenticação gerado |
| `TimeOut` | Long | Timeout da query (padrão: 180s) |
| `AgenciaRemota` | Long | Agência destino (inter-agências) |
| `PostoRemoto` | Long | Posto destino (inter-agências) |

---

### `spaParametro` / `spaParametros` — Parâmetros

Wrappers sobre os parâmetros RDO de uma stored procedure. Suportam serialização para comunicação remota (separador `vbVerticalTab` entre campos, `|` entre atributos).

---

### `spaErro` / `spaErros` — Gestão de Erros

Coleta e classifica erros em dois eixos ortogonais:

**`Erro_Tipo_Externo`** (visão do cliente):

| Valor | Constante | Descrição |
|---|---|---|
| 0 | `OK` | Sem erro |
| 1 | `Negocio` | Regra de negócio violada |
| 2 | `Interno` | Erro interno do sistema |
| 3 | `BancoDados` | Erro de banco de dados |
| 4 | `Comunicacao` | Falha de rede/comunicação |

**`Erro_Tipo_Interno`** (diagnóstico técnico):

| Valor | Constante | Descrição |
|---|---|---|
| 0 | `Err_OK` | Sem erro |
| 1 | `Err_SQLServer` | Erro runtime SQL Server |
| 2 | `Err_SQLTrans` | Falha na transação SQL |
| 3 | `Err_SQLNegocio` | Regra de negócio via SP |
| 4 | `Err_Comunicacao` | Erro de rede |
| 5 | `Err_Spa` | Erro de validação SPA |
| 6 | `Err_Geral` | Erro genérico VB runtime |

**Métodos relevantes de `spaErros`:**

| Método | Descrição |
|---|---|
| `Add()` | Adiciona erro à coleção |
| `Clear()` | Limpa todos os erros |
| `ManipuladorGenerico()` | Exibe erros e opcionalmente dispara exceção VB |
| `ErrosParaString()` | Serializa erros para transmissão remota |
| `StringParaErros()` | Desserializa erros recebidos remotamente |

---

## Enumerações Globais (`Main.bas`)

**`eEstado`** — flags de estado (bitwise):

| Bit | Constante | Descrição |
|---|---|---|
| 0 | `Est_Iniciado` | Apenas inicializado |
| 1 | `Est_Recuperado` | Recuperação bem-sucedida |
| 2 | `Est_Habilitado` | Habilitado |
| 4 | `Est_Configurado` | Configurado |
| 8 | `Est_ConectadoDB` | Conectado ao banco |
| 16 | `Est_ConectadoRede` | Conectado à rede |

**`SPATrace_Flags`:**

| Constante | Descrição |
|---|---|
| `TRACE_DESATIVAR` | Trace desativado |
| `TRACE_MENSAGEM` | Log de mensagens |
| `TRACE_TEMPO` | Log com timestamp |

---

## DLLs Externas

| DLL | Classe Principal | Propósito |
|---|---|---|
| `SPACRED.DLL` | `SPACred.spaCredito` | Operações de crédito/empréstimo |
| `SPAEXTRA.DLL` | `SPAExtra.spaExtensao` | Operações adicionais (extensão padrão) |
| `SPARVA.DLL` | `SPARva.RVA` | Acesso remoto a valores (RVA) |
| `SPATCPIP2.DLL` | — | Comunicação TCP/IP inter-agências |
| `SPAUTIL.DLL` | — | Funções utilitárias |
| `MSRDO20.DLL` | — | Remote Data Objects (Microsoft) |
| `NTSVC.OCX` | — | Log de eventos NT Service |

---

## Padrões de Projeto Utilizados

### 1. Hierarquia de Coleções (Composite)
Cada nível contém uma coleção tipada do nível seguinte. Operações como `Recuperacao()` e `AtivarRecuperacao()` são propagadas para baixo na hierarquia.

### 2. State Machine (Máquina de Estados)
`spaTransacao` percorre um fluxo de estados definido:
```
Iniciada → Executada → Confirmada
                     ↘ Cancelada
```
Transições inválidas são bloqueadas e registradas como erro.

### 3. Result Pattern (sem exceções de negócio)
Erros de negócio nunca propagam como exceções VB. São capturados em `spaErros` e expostos via `ManipuladorGenerico()`. Só exceções de infraestrutura (erros RDO/RTE) podem ser relançadas dependendo de `DispararErroNasExcecoes`.

### 4. Recuperação Automática (Self-Healing)
Dois timers independentes monitoram saúde do sistema:
- **Recuperador (5s):** testa conectividade com banco; reconecta se necessário
- **Sentinela (180s):** verifica se operadores remotos estão responsivos

### 5. Master/Slave para Transações Inter-Agências
Transações distribuídas entre agências usam o modelo mestre/escravo:
- `TRANS_TIPO_MESTRE`: agência originante
- `TRANS_TIPO_ESCRAVA`: agência destino

Protocolo de mensagem via TCP/IP: `TRAN` + código + ação + status + parâmetros (separados por `vbVerticalTab`).

### 6. Aggregation de Erros
Erros são coletados durante o processamento e expostos ao final como coleção. Permite reportar múltiplos erros em uma única operação sem abortar prematuramente.

### 7. Parameter Object
`BaseTransaction` transporta `CorrelationId`, `UserId`, `TenantId` ao longo do fluxo — a transação é criada no ponto de entrada e trafega imutável pelas camadas.

---

## Integração com Banco de Dados

**Tecnologia:** RDO (Remote Data Objects) + SQL Server  
**Banco de dados:** `spabanpara`

**Stored procedures principais:**

| Stored Procedure | Chamada em |
|---|---|
| `spx_Dependencia` | `spaDependencia.Iniciar()` |
| `spx_IniciarTransacao` | `spaOperador.IniciarTransacao()` |
| `spx_[CodigoTransacao]` | `spaOperador.ExecutarTransacao()` |
| `spx_RecuperarTransacoes` | `spaOperador.RecuperarTransacoes()` |
| `spx_RecuperarSituacao` | Verificação de estado de transações pendentes |
| `spx_AgenciaHabilitada` | Validação de roteamento inter-agências |
| `SPX_LogSPAErro2` | `spaErro.LogSPAErro()` — log de erros |

---

## Como Usar — Fluxo Básico

### 1. Inicialização

```vb
' Criar instância raiz
Dim mSPA As New SPATopo

' Criar dependência (agência/posto)
Dim dep As spaDependencia
Set dep = mSPA.CriarDependencia()
dep.Agencia = 1
dep.Posto = 1
dep.SQLDSN = "spabanpara"
dep.Iniciar()

' Login do operador
Dim op As spaOperador
Set op = dep.Login("usuario", "senha", codigoOperador, canal)
```

### 2. Executar uma Transação

```vb
' Iniciar transação (código SPA + chave)
op.IniciarTransacao codigoTransacao, chaveTransacao

' Acessar a transação iniciada
Dim tr As spaTransacao
Set tr = op.spaTransacoes(1)

' Preencher parâmetros de entrada
tr.spaParametros("p_valor").Valor = 1500.00
tr.spaParametros("p_conta").Valor = "12345-6"

' Ciclo de execução
op.ValidarTransacao()   ' opcional — pré-validação
op.ExecutarTransacao()  ' executa a SP

If mSPA.spaErros.Count = 0 Then
    op.ConfirmarTransacao()  ' commit
Else
    op.CancelarTransacao()   ' rollback
    mSPA.spaErros.ManipuladorGenerico()
End If
```

### 3. Verificar Erros

```vb
If mSPA.spaErros.Count > 0 Then
    Dim err As spaErro
    Set err = mSPA.spaErros(1)
    
    Select Case err.Tipo
        Case Negocio:       ' exibir mensagem ao usuário
        Case BancoDados:    ' logar e alertar suporte
        Case Comunicacao:   ' retry / fallback
    End Select
    
    mSPA.spaErros.ManipuladorGenerico
End If
```

### 4. Habilitar Comunicação Inter-Agências

```vb
' No cliente (agência originante)
op.HabilitarClienteRemoto

' Na agência destino (opcional — para receber transações)
op.HabilitarServidorRemoto
```

### 5. Habilitar Trace/Log

```vb
mSPA.AtivarTrace TRACE_MENSAGEM Or TRACE_TEMPO
mSPA.Trace "Mensagem de diagnóstico", TRACE_MENSAGEM
```

---

## Estrutura do Projeto VB6

```
Debug_Simples/
├── DebugSPA.vbg           # Group project (agrupa múltiplos .vbp)
├── DebugSPA.vbp           # Projeto cliente de teste
│   ├── Main.bas           # Módulo principal — instanciação do gSPA e gOperador
│   ├── frmMain.frm        # Formulário principal de debug
│   └── ...
└── SPA2/
    └── SPA2.vbp           # Projeto da DLL
        ├── SPA.cls         # SPATopo
        ├── Depend.cls      # spaDependencia
        ├── Depends.cls     # spaDependencias
        ├── Operad.cls      # spaOperador
        ├── Operads.cls     # spaOperadores
        ├── Transac.cls     # spaTransacao
        ├── Transacs.cls    # spaTransacoes
        ├── Paramet.cls     # spaParametro
        ├── Paramets.cls    # spaParametros
        ├── Erro.cls        # spaErro
        ├── Erros.cls       # spaErros
        ├── Caixa.cls       # spaCaixa
        ├── Indicad.cls     # spaIndicador
        ├── Indicads.cls    # spaIndicadores
        └── Main.bas        # Enumerações e constantes globais
```

---

## Requisitos de Ambiente

| Componente | Requisito |
|---|---|
| Sistema Operacional | Windows (NT/2000/XP ou superior) |
| Runtime VB6 | `MSVBVM60.DLL` |
| RDO | `MSRDO20.DLL` |
| ODBC | Driver SQL Server ODBC configurado com DSN `spabanpara` |
| DLLs complementares | `SPATCPIP2.DLL`, `SPAUTIL.DLL`, `SPAEXTRA.DLL`, `SPACRED.DLL`, `SPARVA.DLL` |
| NT Service Log | `NTSVC.OCX` (para ambientes de serviço Windows) |

---

## Referências

- Projeto cliente de debug: `Debug_Simples/DebugSPA.vbp`
- Group project: `Debug_Simples/DebugSPA.vbg`
- Código-fonte da DLL: `SPA2/Codigo_fonte/SPA2/SPA2.vbp`
