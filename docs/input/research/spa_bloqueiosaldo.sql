if exists (select * from sysobjects where id = object_id('spa_bloqueiosaldo') and sysstat & 0xf = 4 )
    drop procedure spa_bloqueiosaldo
GO
 
CREATE PROCEDURE dbo.spa_BloqueioSaldo  
----------------------------------------------------------------------------------  
--Reservado (obrigatorio em todas as transacoes) para o SPA-----------------------  
--Quem (Autor)?	                                                        ----------  
 @pchrOperador             CHAR(08)                                     ----------  
,@pchrSupervisor           CHAR(08)                                     ----------  
,@pchrEstacao              VARCHAR(15)                                  ----------
,@ptinCanal                TINYINT                                      ----------
--O que?	                                                            ----------
,@pintTransacao            INTEGER                                      ----------
,@pchrTransacaoTipo        CHAR(01)                                     ----------  
--Origem?	                                                            ----------  
,@pdatContabil1            SMALLDATETIME = '01/01/1900' OUTPUT	        ----------  
,@psmlAgencia1             SMALLINT	                                    ----------
,@ptinPosto1               TINYINT                                      ----------
,@pintNSU1                 INTEGER = 0                  OUTPUT	        ----------
,@pintNSUGrupo1            INTEGER = 0                  OUTPUT	        ----------  
--Destino?	                                                            ----------  
,@pdatContabil2            SMALLDATETIME = '01/01/1900' OUTPUT	        ----------  
,@psmlAgencia2             SMALLINT                     OUTPUT	        ----------  
,@ptinPosto2               TINYINT                      OUTPUT	        ----------
--Log                                                                   ----------  
,@pvchLog                  VARCHAR(255) = ''                            ----------
,@pintAutenticacao         INTEGER = 0                  OUTPUT          ----------
--Controle                                                              ----------  
,@pbitLocal                BIT = 1                      OUTPUT          ----------
,@ptinAcao                 TINYINT                                      ----------
,@ptinEstado0              TINYINT                                      ----------  
,@ptinEstado1              TINYINT                                      ----------
,@ptinReplicacao           TINYINT                                      ----------
,@pdatContabil             SMALLDATETIME                                ----------
,@pintNSUUltimo            INTEGER                                      ----------
--,@pintNSUCancela INTEGER	                                            ----------  
,@pvchAreaSPA              VARCHAR(255)                                 ----------  
--Reservado (obrigatorio em todas as transacoes) para o Usuario-------------------  
,@pvchAreaUsuario          VARCHAR(255) = ''	        OUTPUT          ----------  
----------------------------------------------------------------------------------  
----------------------------------------------------------------------------------  
--Parametros Livres (Usados pela transacao)---------------------------------------  
--Conta (de acordo com o produto)?                                      ----------
,@psmlProduto              TINYINT                                      ----------
,@psmlContaAg              SMALLINT                     OUTPUT          ----------
,@pnumConta                NUMERIC(20,0)                                ----------
,@ptinTipoBloqueio         TINYINT                                      ----------
,@pnumBloqueio             NUMERIC(15,2) = 0                            ----------
,@pnumBloqueado            NUMERIC(15,2) = 0            OUTPUT          ----------
,@pchrJustificativa        CHAR(70) = ''                                ----------
--SQL044 END                                                            ----------
,@pbitFEP                  BIT           = 0            OUTPUT          ----------
----------------------------------------------------------------------------------
,@psmlVariacao             SMALLINT      = 2            OUTPUT          ----------
AS                                                                      ----------    
--Reservado (obrigatorio em todas as transacoes)----------------------------------  
SET ARITHABORT ON                                                       ----------  
SET DATEFORMAT dmy	                                                    ----------  
SET NOCOUNT ON                                                          ----------  
SET XACT_ABORT ON                                                       ----------  
--Para tipo de poupança                                                 ----------  
DECLARE @csmlVariacaoAntiga SMALLINT                                    ----------  
DECLARE @csmlVariacaoNova   SMALLINT                                    ----------  
SELECT  @csmlVariacaoAntiga	= 1                                         ----------  
       ,@csmlVariacaoNova	= 2                                         ----------      
                                                                        ----------  
--Valores possiveis de @ptinEstado0                                     ----------  
DECLARE  @ctinSolicitada  TINYINT                                       ----------  
		,@ctinAutorizada TINYINT                                        ----------  
		,@ctinConfirmada TINYINT                                        ----------  
		,@ctinCancelada  TINYINT                                        ----------  
SELECT   @ctinSolicitada = 0                                            ----------  
		,@ctinAutorizada = 1                                            ----------  
		,@ctinConfirmada = 2                                            ----------  
		,@ctinCancelada  = 9                                            ----------  
		                                                                ----------  
--Operandos para @ptinAcao                                              ----------  
DECLARE  @ctinValidar TINYINT                                           ----------  
		,@ctinExecutar TINYINT                                          ----------  
		,@ctinConfirmar TINYINT                                         ----------  
		,@ctinCancelar TINYINT                                          ----------  
		,@ctinRegistrar TINYINT                                         ----------  
SELECT   @ctinValidar = 1                                               ----------  
		,@ctinExecutar = 2                                              ----------  
		,@ctinConfirmar = 4                                             ----------  
		,@ctinCancelar = 8                                              ----------  
		,@ctinRegistrar = 16                                            ----------  
                                                                        ----------
EXEC spx_Inicio  @psmlAgencia1	                                        ----------  
				,@ptinPosto1	                                        ----------  
				,@pintTransacao	                                        ----------  
				,@ptinEstado0	                                        ----------  
				,@pdatContabil	                                        ----------  
				,@pintNSU1      OUTPUT	                                ----------  
				,@pintNSUGrupo1 OUTPUT                                  ----------  
IF @@error > 0 RETURN -1	                                            ----------  
----------------------------------------------------------------------------------  
--Transacao-----------------------------------------------------------------------  
DECLARE @intRetCode INTEGER                                             ----------  
----------------------------------------------------------------------------------  
--Transacao-----------------------------------------------------------------------  
--Para controle da transacao                                            ----------  
DECLARE @bitTrancount BIT                                               ----------  
SELECT @bitTrancount = 0                                                ----------  
----------------------------------------------------------------------------------  
DECLARE  @cchrContaAtiva            CHAR(01)  
		,@cchrContaBloqCred         CHAR(01)  
		,@cchrContaBloqDeb          CHAR(01)  
		,@cchrContaInativa          CHAR(01)  
		,@chrContaBloqueio          CHAR(01)  
		,@cchrContabBloqRecadastro  CHAR(01)  
		,@cchrContabBloqDebitoJUD   CHAR(01)  
		,@ctinBloqTotal             TINYINT  
		,@ctinDesbloqTotal          TINYINT  
		,@ctinBloqValorJud          TINYINT  
		,@ctinDesbloqValorJud       TINYINT  
		,@ctinBloqValor24           TINYINT  
		,@ctinDesbloqValor24        TINYINT  
		,@ctinBloqValor99           TINYINT  
		,@ctinDesbloqValor99        TINYINT  
		,@ctinBloqSaldoCredito      TINYINT  
		,@ctinBloqBcoCidadao        TINYINT  
        ,@ctinDesbloqBcoCidadao     TINYINT  
        ,@ctinBloqCompras24	        TINYINT  
        ,@ctinDesbloqCompras24	    TINYINT	 
 
SELECT   @cchrContaAtiva            = '1'  
		,@cchrContaBloqCred         = '2'  
		,@cchrContaBloqDeb          = '3'  
		,@cchrContaInativa          = '4'  
		,@cchrContabBloqRecadastro  = '9'  
		,@cchrContabBloqDebitoJUD   = ''  
		,@ctinBloqTotal             = 1  
		,@ctinBloqValorJud          = 2  
		,@ctinDesbloqTotal          = 3  
		,@ctinDesbloqValorJud       = 4  
		,@ctinBloqValor24           = 5  
		,@ctinBloqValor99           = 6  
		,@ctinDesbloqValor24        = 7  
		,@ctinDesbloqValor99        = 8  
		,@ctinBloqSaldoCredito      = 9  
		,@ctinBloqBcoCidadao        = 10  
		,@ctinDesbloqBcoCidadao     = 11  
		,@ctinBloqCompras24         = 13 --13 – Bloqueio de Compras 24h  
		,@ctinDesbloqCompras24      = 14 --14 – Desbloqueio de Compras 24h  
-------------------------------------------------------------------------------  
 
--AGENCIA DESTINO FEP  
DECLARE  @smlAgenciaFEP SMALLINT  
		,@tinPostoFEP   TINYINT  
 
IF @psmlProduto=22 
BEGIN  
	EXEC @intRetCode = spx_RotaDEPJ   @psmlAgencia1 = @psmlAgencia1  
									, @ptinPosto1 = @ptinPosto1  
									, @pchrTransacaoTipo = @pchrTransacaoTipo  
									, @psmlContaAg = @psmlContaAg OUTPUT  
									, @pnumConta = @pnumConta -- 20 digitos  
									, @psmlAgencia2 = @psmlAgencia2 OUTPUT  
									, @ptinPosto2 = @ptinPosto2 OUTPUT  
									, @ptinAcao = @ptinAcao OUTPUT  
									, @pbitLocal = @pbitLocal OUTPUT  
									, @psmlAgenciaFEP = @smlAgenciaFEP OUTPUT  
									, @ptinPostoFEP = @tinPostoFEP OUTPUT  
									, @pbitFEP = @pbitFEP OUTPUT  
 
END  
ELSE  
BEGIN  
 
	EXEC @intRetCode = spx_ProdutoRota   @psmlProduto = @psmlProduto  
										,@psmlContaAg	= @psmlContaAg	OUTPUT  
										,@pnumConta	= @pnumConta  
										,@psmlAgencia1 = @psmlAgencia1  
										,@ptinPosto1	= @ptinPosto1  
										,@pchrTransacaoTipo = @pchrTransacaoTipo  
										,@psmlAgencia2 = @psmlAgencia2 OUTPUT  
										,@ptinPosto2 = @ptinPosto2 OUTPUT  
										,@ptinAcao	= @ptinAcao OUTPUT  
										,@pbitLocal = @pbitLocal OUTPUT  
										,@psmlAgenciaFEP = @smlAgenciaFEP OUTPUT  
										,@ptinPostoFEP = @tinPostoFEP OUTPUT  
										,@pbitFEP = @pbitFEP OUTPUT  
END  
 
IF @@ERROR <> 0 OR @intRetCode <> 0  
RETURN 1  
 
-- Iniciar Transacao -------------------------------------------------------------  
IF @@TRANCOUNT = 0  
BEGIN  
    BEGIN TRANSACTION
    SELECT @bitTrancount = 1  
END  
 
SELECT @pchrJustificativa = REPLACE(@pchrJustificativa, char(13) + char(10), '')  
SELECT @pchrJustificativa = REPLACE(@pchrJustificativa, char(9), '')  
SELECT @pchrJustificativa = REPLACE(@pchrJustificativa, char(35), '')  
 
-------------------------------------------------------------------------------  
-- Registrar ------------------------------------------------------------------  
-------------------------------------------------------------------------------  
IF @ptinAcao & @ctinRegistrar = @ctinRegistrar  
BEGIN  
    DECLARE @chrDadoOperador CHAR(36)  
    SELECT @chrDadoOperador = 'CAIXA ' + @pchrOperador  
 
    -- BLOQUEIO POR VALOR E TOTAL (JUD)  
    --IF @ptinTipoBloqueio = @ctinBloqTotal OR @ptinTipoBloqueio = @ctinBloqValorJud  
    IF @ptinTipoBloqueio in (@ctinBloqTotal , @ctinBloqValorJud ,@ctinDesbloqTotal,@ctinDesbloqValorJud)
        SELECT @pvchLog = RIGHT(CONVERT(CHAR(03), @ptinTipoBloqueio + 100), 2)
				        + RIGHT(CONVERT(CHAR(18), CONVERT(NUMERIC, @pnumBloqueado * 100) + 100000000000000000), 17)
				        + LEFT('CCSJUD ' + @pchrOperador + REPLICATE(' ', 36), 36)
				        + dbo.fcx_fv('A',@pchrJustificativa,70)
				        + CASE WHEN @psmlProduto = 2
				               THEN dbo.fcx_fv('N',@psmlVariacao,2)
				          ELSE '00'  
                          END  
				        + dbo.fcx_fv('N',@psmlContaAg,4)
    ELSE 
    -- DESBLOQUEIO POR VALOR E TOTAL (JUD)  
    IF @ptinTipoBloqueio = @ctinDesbloqTotal OR @ptinTipoBloqueio = @ctinDesbloqValorJud  
        SELECT @pvchLog = RIGHT(CONVERT(CHAR(03), @ptinTipoBloqueio + 100), 2)  
				        + RIGHT(CONVERT(CHAR(18), CONVERT(NUMERIC, @pnumBloqueado * 100) + 100000000000000000), 17)  
				        + LEFT('CCSJUD ' + @pchrOperador + REPLICATE(' ', 36), 36)	 
				        + dbo.fcx_fv('A',@pchrJustificativa,70)  
				        + CASE WHEN @psmlProduto =2  
				               THEN dbo.fcx_fv('N',@psmlVariacao,2)  
				          ELSE '00' 
                          END  
				        + dbo.fcx_fv('N',@psmlContaAg,4)	 
    ELSE
    -- BLOQUEIO COMPRAS 24H  
    IF @ptinTipoBloqueio = @ctinBloqCompras24  
        SELECT @pvchLog = RIGHT(CONVERT(CHAR(03), @ptinTipoBloqueio + 100), 2)  
				        + RIGHT(CONVERT(CHAR(18), CONVERT(NUMERIC, @pnumBloqueado * 100) + 100000000000000000), 17)  
				        + dbo.fcx_fv('A', @chrDadoOperador ,36)  
				        + dbo.fcx_fv('A',@pchrJustificativa,70)	 
				        + CASE WHEN @psmlProduto =2  
				        THEN dbo.fcx_fv('N',@psmlVariacao,2) --trn:23040001 [pos:34,2]  
				        ELSE '00' 
                        END  
				        + dbo.fcx_fv('N',@psmlContaAg,4)	 
    ELSE 
    -- BLOQUEIO SALDO DIA  
    IF @ptinTipoBloqueio = @ctinBloqValor24  
        SELECT @pvchLog = '24'  
				        + RIGHT(CONVERT(CHAR(18), CONVERT(NUMERIC, @pnumBloqueado * 100) + 100000000000000000), 17)  
				        + dbo.fcx_fv('A', @chrDadoOperador ,36)  
				        + dbo.fcx_fv('A',@pchrJustificativa,70)	 
				        + CASE WHEN @psmlProduto =2  
				               THEN dbo.fcx_fv('N',@psmlVariacao,2) --trn:23040001 [pos:34,2]  
				          ELSE '00' 
                          END  
				        + dbo.fcx_fv('N',@psmlContaAg,4)	 
    ELSE     
    -- BLOQUEIO INDETERMINADO  
    IF @ptinTipoBloqueio = @ctinBloqValor99  
    -- O codigo '98' substituiu o '99' por conter a agencia da conta na parte variavel,  
    -- possibilitando a recuperacao desta informacao pela TOTVS  
    -- Caso haja alguma agencia com a versao desta procedure desatualizada, ainda gravara 99  
    -- e a TOTVS ira recuperar a agencia na parte fixa do LOG  
        SELECT @pvchLog = '98'  
				        + RIGHT(CONVERT(CHAR(18), CONVERT(NUMERIC, @pnumBloqueado * 100) + 100000000000000000), 17)  
				        + dbo.fcx_fv('A', @chrDadoOperador ,36)  
				        + dbo.fcx_fv('A',@pchrJustificativa,70)	 
				        + CASE WHEN @psmlProduto =2  
				        THEN dbo.fcx_fv('N',@psmlVariacao,2) --trn:23040001 [pos:34,2]  
				        ELSE '00' 
                        END  
				        + dbo.fcx_fv('N',@psmlContaAg,4)	 
    ELSE 
    -- DESBLOQUEIO COMPRAS 24H  
    IF @ptinTipoBloqueio = @ctinDesbloqCompras24  
        SELECT @pvchLog = RIGHT(CONVERT(CHAR(03), @ptinTipoBloqueio + 100), 2)  
				        + RIGHT(CONVERT(CHAR(18), CONVERT(NUMERIC, @pnumBloqueado * 100) + 100000000000000000), 17)  
				        + dbo.fcx_fv('A', @chrDadoOperador ,36)  
				        + dbo.fcx_fv('A',@pchrJustificativa,70)	 
				        + CASE WHEN @psmlProduto =2  
				               THEN dbo.fcx_fv('N',@psmlVariacao,2) --trn:23040002 [pos:20,2]  
				          ELSE '00' 
                          END  
				        + dbo.fcx_fv('N',@psmlContaAg,4)	 
    ELSE 
    -- DESBLOQUEIO SALDO DIA  
    IF @ptinTipoBloqueio = @ctinDesbloqValor24  
        SELECT @pvchLog = '24'  
				        + RIGHT(CONVERT(CHAR(18), CONVERT(NUMERIC, @pnumBloqueado * 100) + 100000000000000000), 17)  
				        + dbo.fcx_fv('A', @chrDadoOperador ,36)  
				        + dbo.fcx_fv('A',@pchrJustificativa,70)	 
				        + CASE WHEN @psmlProduto =2  
				               THEN dbo.fcx_fv('N',@psmlVariacao,2) --trn:23040002 [pos:20,2]  
				          ELSE '00' 
                          END  
				        + dbo.fcx_fv('N',@psmlContaAg,4)	 
    ELSE 
    -- DESBLOQUEIO SALDO INDETERMINADO  
    IF @ptinTipoBloqueio = @ctinDesbloqValor99  
    -- O codigo '98' substituiu o '99' por conter a agencia da conta na parte variavel,  
    -- possibilitando a recuperacao desta informacao pela TOTVS  
    -- Caso haja alguma agencia com a versao desta procedure desatualizada, ainda gravara 99  
    -- e a TOTVS ira recuperar a agencia na parte fixa do LOG  
        SELECT @pvchLog = '98'  
				        + RIGHT(CONVERT(CHAR(18), CONVERT(NUMERIC, @pnumBloqueado * 100) + 100000000000000000), 17)	 
				        + dbo.fcx_fv('A', @chrDadoOperador ,36)  
				        + dbo.fcx_fv('A',@pchrJustificativa,70)	 
				        + CASE WHEN @psmlProduto =2  
				               THEN dbo.fcx_fv('N',@psmlVariacao,2) --trn:23040002 [pos:20,2]  
				          ELSE '00' 
                          END  
				        + dbo.fcx_fv('N',@psmlContaAg,4)	 
    ELSE 
    -- BLOQUEIO BANCO CIDAD+O  
    IF @ptinTipoBloqueio = @ctinBloqBcoCidadao  
        SELECT @pvchLog = '10'  
				        + RIGHT(CONVERT(CHAR(18), CONVERT(NUMERIC, @pnumBloqueado * 100) + 100000000000000000), 17)  
				        + dbo.fcx_fv('A', @chrDadoOperador ,36)  
				        + dbo.fcx_fv('A',@pchrJustificativa,70)  
				        + '00'  
				        + dbo.fcx_fv('N',@psmlContaAg,4)	 
    ELSE 
    -- DESBLOQUEIO BANCO CIDAD+O  
    IF @ptinTipoBloqueio = @ctinDesbloqBcoCidadao  
        SELECT @pvchLog = '11'  
				        + RIGHT(CONVERT(CHAR(18), CONVERT(NUMERIC, @pnumBloqueado * 100) + 100000000000000000), 17)  
				        + dbo.fcx_fv('A', @chrDadoOperador ,36)  
				        + dbo.fcx_fv('A',@pchrJustificativa,70)  
				        + '00'  
				        + dbo.fcx_fv('N',@psmlContaAg,4)	 
    ELSE
        -- DEMAIS BLOQUEIOS
        SELECT @pvchLog = dbo.fcx_FV('N', @ptinTipoBloqueio, 2)  
				        + dbo.fcx_FV('N', @pnumBloqueado, 17)
				        + dbo.fcx_fv('A', @chrDadoOperador ,36)  
				        + dbo.fcx_fv('A',@pchrJustificativa,70)	 
				        + CASE WHEN @psmlProduto = 2 THEN dbo.fcx_fv('N',@psmlVariacao,2) --trn:23040002 [pos:20,2]  
				                                     ELSE '00' 
                           END  
				        + dbo.fcx_fv('N',@psmlContaAg,4)	  
    -- Gravar Log  
    IF @psmlProduto=22 
    BEGIN  
        DECLARE @vchLog2 CHAR(20)  
        SELECT  @vchLog2=LEFT(REPLICATE(20,'0')+CONVERT(VARCHAR(20),@pnumConta),20)  
 
        EXEC @intRetCode = spx_Log2  @pchrOperador       = @pchrOperador  
							        ,@pchrSupervisor     = @pchrSupervisor  
							        ,@pchrEstacao        = @pchrEstacao  
							        ,@ptinCanal	         = @ptinCanal  
							        ,@pintTransacao      = @pintTransacao  
							        ,@pchrTransacaoTipo  = @pchrTransacaoTipo  
							        ,@pdatContabil1      = @pdatContabil1 OUTPUT  
							        ,@psmlAgencia1       = @psmlAgencia1  
							        ,@ptinPosto1	     = @ptinPosto1  
							        ,@pintNSU1           = @pintNSU1 OUTPUT  
							        ,@pintNSUGrupo1      = @pintNSUGrupo1 OUTPUT  
							        ,@pdatContabil2      = @pdatContabil2 OUTPUT  
							        ,@psmlAgencia2       = @smlAgenciaFEP  
							        ,@ptinPosto2         = @tinPostoFEP  
							        ,@pvchLog            = @vchLog2  
							        ,@pbitLocal          = @pbitLocal  
							        ,@ptinAcao           = @ptinAcao  
							        ,@ptinEstado0        = @ptinEstado0  
							        ,@ptinEstado1        = @ptinEstado1  
							        ,@ptinReplicacao     = @ptinReplicacao  
							        ,@pintNSUUltimo      = @pintNSUUltimo  
							        ,@pvchAreaSPA        = @pvchAreaSPA  
							        ,@pvchInfo3          = @pvchAreaUsuario  
							        ,@pchrTipoLancamento = 'N'  
							        ,@pintAutenticacao   = @pintAutenticacao OUTPUT  
							        ,@psmlHistorico      = 0  
							        ,@pintDocumento      = 0  
							        ,@pnumDinheiroConf   = @pnumBloqueado  
							        ,@pnumCheque         = 0  
							        ,@pnumCPMF           = 0  
							        ,@psmlProduto        = @psmlProduto  
							        ,@psmlContaAg        = @psmlContaAg  
							        ,@pintConta          = 0 --0= @pnumConta NO pvchLog  
							        ,@pbitFEP            = @pbitFEP  
        END  
    ELSE
    BEGIN  
    EXEC @intRetCode = spx_Log2  @pchrOperador       = @pchrOperador  
							    ,@pchrSupervisor     = @pchrSupervisor  
							    ,@pchrEstacao        = @pchrEstacao  
							    ,@ptinCanal	         = @ptinCanal  
							    ,@pintTransacao      = @pintTransacao  
							    ,@pchrTransacaoTipo  = @pchrTransacaoTipo  
							    ,@pdatContabil1      = @pdatContabil1 OUTPUT  
							    ,@psmlAgencia1       = @psmlAgencia1  
							    ,@ptinPosto1	     = @ptinPosto1  
							    ,@pintNSU1           = @pintNSU1 OUTPUT  
							    ,@pintNSUGrupo1      = @pintNSUGrupo1 OUTPUT  
							    ,@pdatContabil2      = @pdatContabil2 OUTPUT  
							    ,@psmlAgencia2       = @smlAgenciaFEP  
							    ,@ptinPosto2         = @tinPostoFEP  
							    ,@pvchLog            = @pvchLog  
							    ,@pbitLocal          = @pbitLocal  
							    ,@ptinAcao           = @ptinAcao  
							    ,@ptinEstado0        = @ptinEstado0  
							    ,@ptinEstado1        = @ptinEstado1  
							    ,@ptinReplicacao     = @ptinReplicacao  
							    ,@pintNSUUltimo      = @pintNSUUltimo  
							    ,@pvchAreaSPA        = @pvchAreaSPA  
							    ,@pvchInfo3          = @pvchAreaUsuario  
							    ,@pchrTipoLancamento = 'N'  
							    ,@pintAutenticacao   = @pintAutenticacao OUTPUT  
							    ,@psmlHistorico      = 0  
							    ,@pintDocumento      = 0  
							    ,@pnumDinheiroConf   = @pnumBloqueado  
							    ,@pnumCheque         = 0  
							    ,@pnumCPMF           = 0  
							    ,@psmlProduto        = @psmlProduto  
							    ,@psmlContaAg        = @psmlContaAg  
							    ,@pintConta          = @pnumConta  
							    ,@pbitFEP            = @pbitFEP  
							    ,@pbitDinheiroConf 	 = 1  
    END --END IF  
 
    IF @@ERROR <> 0 OR @intRetCode <> 0  
	BEGIN  
		IF @bitTrancount = 1 ROLLBACK TRANSACTION  
		RAISERROR('Erro na gravacao do log.',11,1) WITH SETERROR  
		RETURN 1  
	END  
END  
 
----------------------------------------------------------------------------------  
-- VALIDAR / EXECUTAR  
----------------------------------------------------------------------------------  
IF @ptinAcao & @ctinExecutar = @ctinExecutar  
BEGIN  
    EXEC @intRetCode = spx_LancBloqueio  @pdatContabil     = @pdatContabil  
									    ,@ptinCanal        = @ptinCanal  
									    ,@psmlAgencia1     = @psmlAgencia1  
									    ,@ptinPosto1       = @ptinPosto1  
									    ,@pintNsu          = @pintNSU1  
									    ,@psmlAgencia2     = @psmlAgencia2  
									    ,@ptinPosto2       = @ptinPosto2  
									    ,@psmlProduto      = @psmlProduto  
									    ,@psmlContaAg      = @psmlContaAg  
									    ,@pnumConta        = @pnumConta  
									    ,@pintTransacao    = @pintTransacao  
									    ,@ptinTipoBloqueio = @ptinTipoBloqueio  
									    ,@pnumBloqueio     = @pnumBloqueio  
									    ,@pnumBloqueado    = @pnumBloqueado OUTPUT  
									    ,@ptinAcao         = @ptinAcao  
									    ,@pvchLog          = @pvchLog  
									    ------------------------------------------------  
									    ,@psmlVariacao	   = @psmlVariacao -- Poupança MT-567
 
    IF @@ERROR <> 0 OR @intRetCode <> 0  
	BEGIN  
		IF @bitTrancount = 1 ROLLBACK TRANSACTION  
		RETURN 1  
	END  
END
 
-- Finaliza transacao SQL  
IF @bitTrancount = 1 COMMIT TRANSACTION  
GO

