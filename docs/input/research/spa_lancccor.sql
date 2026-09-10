if exists (select * from sysobjects where id = object_id('spa_lancccor') and sysstat & 0xf = 4 )
    drop procedure spa_lancccor
GO
 
 
 
 
 
CREATE PROCEDURE dbo.spa_LancCCOR
----------------------------------------------------------------------------------
--Reservado (obrigatorio em todas as transacoes) para o SPA-----------------------
--Quem (Autor)?						                            		----------
 @pchrOperador                    CHAR(08)				                ----------
,@pchrSupervisor                  CHAR(08)				                ----------
,@pchrEstacao                     VARCHAR(15)				            ----------
,@ptinCanal                       TINYINT				                ----------
--O que?								                                ----------
,@pintTransacao                   INTEGER				                ----------
,@pchrTransacaoTipo               CHAR(01) --P-Mestre, R-Escrava        ----------
--Origem?								                                ----------
,@pdatContabil1                   SMALLDATETIME = '01/01/1900' OUTPUT	----------
,@psmlAgencia1                    SMALLINT		        	            ----------
,@ptinPosto1		  	          TINYINT			                    ----------
,@pintNSU1                        INTEGER = 0  	OUTPUT			        ----------
,@pintNSUGrupo1                   INTEGER = 0 	OUTPUT			        ----------
--Destino?							                                    ----------
,@pdatContabil2                   SMALLDATETIME = '01/01/1900' OUTPUT	----------
,@psmlAgencia2                    SMALLINT	    	           OUTPUT	----------
,@ptinPosto2      		          TINYINT	      	           OUTPUT	----------
--Log                   						                        ----------
,@pvchLog                         VARCHAR(600) = ''                     ----------
,@pintAutenticacao                INTEGER  = 0	               OUTPUT   ----------
--Controle         							                            ----------
,@pbitLocal                       BIT = 1       OUTPUT                  ----------
,@ptinAcao                        TINYINT       			            ----------
,@ptinEstado0                     TINYINT				                ----------
,@ptinEstado1                     TINYINT				                ----------
,@ptinReplicacao                  TINYINT				                ----------
,@pdatContabil                    SMALLDATETIME				            ----------
,@pintNSUUltimo                   INTEGER				                ----------
,@pvchAreaSPA                     VARCHAR(255)				            ----------
--Reservado (obrigatorio em todas as transacoes) para o Usuario-------------------
,@pvchAreaUsuario		          VARCHAR(255)  = ''	OUTPUT 		    ----------
----------------------------------------------------------------------------------
--Parametros Livres (Usados pela transacao)---------------------------------------
--Parametros padrao para transacoes de produtos (lancamentos) --------------------
--Conta (de acordo com o produto)?
,@psmlContaAg                     SMALLINT				OUTPUT
,@pintConta                       INTEGER
--Lancamento?
,@pchrTipoLancamento		      CHAR(1)		= 'N' --'N'=Normal, 'C'=Complementar
,@psmlHistorico                   SMALLINT
,@pintDocumento                   INTEGER		= 0
,@pnumValor                       NUMERIC(15,2) = 0
,@ptinSaldoValidar                TINYINT = 0    -- 0 - Saldo Saque \ 1 - Saldo CCOR  
--SQL044 BEGIN
,@pvchCMC7                        VARCHAR(30)   = ''                   ----------
--SQL044 END
,@pbitFEP                         BIT           = 0		        OUTPUT
,@pchrConvenio					  VARCHAR(09)   = '000000000'   OUTPUT 
,@pvchJustificativa               VARCHAR (256) = ''            OUTPUT
,@pvchIDLegado                    VARCHAR(36)   = ''
,@pvchInfoExtrato                 VARCHAR(40)   = ''
,@pintTransacaoExtCx              INTEGER       = 0
AS
----------------------------------------------------------------------------------
--Reservado (obrigatorio em todas as transacoes)----------------------------------
SET ARITHABORT ON 							                            ----------

SET DATEFORMAT dmy							                            ----------
SET NOCOUNT ON   							                            ----------
SET LOCK_TIMEOUT 10000
                                                                        ----------
--Para controle da transacao                                            ----------
DECLARE	@bitTrancount     BIT                                           ----------
SELECT  @bitTrancount     = 0                                           ----------
                                                                        ----------
--Valores possiveis de @ptinEstado0                                     ----------
DECLARE @ctinSolicitada   TINYINT                                       ----------
       ,@ctinAutorizada   TINYINT                                       ----------
       ,@ctinConfirmada   TINYINT                                       ----------
       ,@ctinCancelada    TINYINT                                       ----------
				                                                        ----------
SELECT  @ctinSolicitada   = 0                                           ----------
       ,@ctinAutorizada   = 1     					                    ----------
       ,@ctinConfirmada   = 2                                           ----------
       ,@ctinCancelada    = 9                                           ----------
                                                                        ----------
--Operandos para @ptinAcao                                              ----------
DECLARE @ctinValidar      TINYINT                                       ----------
       ,@ctinExecutar     TINYINT                                       ----------
       ,@ctinConfirmar    TINYINT                                       ----------
       ,@ctinCancelar     TINYINT                                       ----------
       ,@ctinRegistrar    TINYINT                                       ----------
				                                                        ----------
SELECT  @ctinValidar      = 1                                           ----------
       ,@ctinExecutar     = 2                                           ----------
       ,@ctinConfirmar    = 4                                           ----------
       ,@ctinCancelar     = 8                                           ----------
       ,@ctinRegistrar    = 16                                          ----------
				                                                        ----------
EXEC spx_Inicio @psmlAgencia1						                    ----------
               ,@ptinPosto1						                        ----------
               ,@pintTransacao						                    ----------
               ,@ptinEstado0						                    ----------
               ,@pdatContabil						                    ----------
               ,@pintNSU1 	OUTPUT					                    ----------
               ,@pintNSUGrupo1 	OUTPUT                                  ----------
IF @@ERROR <> 0 RETURN 1							                    ----------
----------------------------------------------------------------------------------
--Transacao-----------------------------------------------------------------------
-- Constantes
DECLARE  @cintTRANS_0_ExtraCaixaDB  	INTEGER
    	,@cintTRANS_0_ExtraCaixaCR	    INTEGER
	    ,@cintTRANS_1_ExtraCaixa	    INTEGER
        ,@csmlHIST_EST_Credito          SMALLINT
        ,@cSMLHIST_EST_Debito           SMALLINT
SELECT   @cintTRANS_0_ExtraCaixaDB = 90140000
        ,@cintTRANS_0_ExtraCaixaCR = 90150000
        ,@cintTRANS_1_ExtraCaixa 	 = 106
        ,@csmlHIST_EST_Credito     = 9614
        ,@csmlHIST_EST_Debito      = 9248
DECLARE  @cchrProdCCOR            CHAR(04)
SELECT   @cchrProdCCOR            = '0001'
-- Variaveis
DECLARE  @chrContaAg              CHAR(04)
    	,@varMsg                  VARCHAR(100)
        ,@chrDataContabil         CHAR(08)
        ,@intRetCode              INTEGER
        ,@chrHistorico            CHAR(04)
        ,@chrDocumento            CHAR(07)
        ,@intTransacao            INTEGER
        ,@bitForcarLancamento     BIT
        ,@chrNatureza             CHAR(01)
SELECT   @chrContaAg   = RIGHT(CONVERT(CHAR(05), @psmlContaAg + 10000), 4)
        ,@chrHistorico = RIGHT(CONVERT(CHAR(05), @psmlHistorico + 10000), 4)
        ,@chrDocumento = RIGHT(CONVERT(CHAR(08), @pintDocumento + 10000000), 7)
        ,@bitForcarLancamento = CASE WHEN @pchrSupervisor = ''
                                     THEN 0
                                     ELSE 1
                                END
        ,@intRetCode              = 0
 
--AGENCIA DESTINO FEP
DECLARE @smlAgenciaFEP            SMALLINT
       ,@tinPostoFEP              TINYINT 
 
--ROTEAMENTO DE MENSAGEM
EXEC  @intRetCode = spx_ProdutoRota	  @psmlProduto     	= 1
                                	 ,@psmlContaAg	 	= @psmlContaAg   OUTPUT
                                	 ,@pnumConta	 	= @pintConta
                                	 ,@psmlAgencia1   	= @psmlAgencia1
                                	 ,@ptinPosto1	 	= @ptinPosto1
                                     ,@pchrTransacaoTipo= @pchrTransacaoTipo
                                	 ,@psmlAgencia2   	= @psmlAgencia2  OUTPUT
                                	 ,@ptinPosto2     	= @ptinPosto2    OUTPUT
                                	 ,@ptinAcao	 	    = @ptinAcao      OUTPUT
                                	 ,@pbitLocal        = @pbitLocal     OUTPUT
                                     ,@psmlAgenciaFEP   = @smlAgenciaFEP OUTPUT
                                     ,@ptinPostoFEP     = @tinPostoFEP   OUTPUT
                                     ,@pbitFEP          = @pbitFEP       OUTPUT
 
IF @@ERROR <> 0 OR @intRetCode <> 0
    RETURN 1
 
-- Validar -----------------------------------------------------------------------
IF @ptinAcao & @ctinValidar = @ctinValidar	--> 0xf   Acao = Somente Validar ...
                                --  pq spx_LancamentoProduto valida novamente na execucao.
BEGIN
 
 
    --VALIDA BLOQUEIO DA CONTA POR TRANSAÇÃO
    EXEC @intRetCode = spx_ValidaProdutoContaBloqueio    @psmlProduto       = @cchrProdCCOR
                                                        ,@psmlContaAg       = @psmlContaAg
                                                        ,@pnumConta         = @pintConta
                                                        ,@pintTransacao     = @pintTransacao
    IF @@ERROR <> 0 OR @intRetCode <> 0  
        RETURN 1 
 
    EXEC @intRetCode = spx_LancamentoProduto 
                                    @pdatContabil         = @pdatContabil
                                   ,@psmlAgencia1         = @psmlAgencia1 
                                   ,@ptinPosto1           = @ptinPosto1
                                   ,@pintNSU              = @pintNSU1  
                                   ,@psmlAgencia2         = @psmlAgencia2
                                   ,@ptinPosto2           = @ptinPosto2
                                   ,@psmlProduto          = @cchrProdCCOR               
                                   ,@psmlContaAg          = @psmlContaAg
                                   ,@pnumConta            = @pintConta
                                   ,@psmlHistorico        = @psmlHistorico
                                   ,@pintDocumento        = @pintDocumento
                                   ,@pnumValor            = @pnumValor
                                   ,@pbitForcarLancamento = @bitForcarLancamento
                                   ,@pbitApenasValidar    = 1
                                   ,@ptinSaldoValidar     = @ptinSaldoValidar
                                   ,@ptinCanal            = @ptinCanal  
                                   ,@ptinAcao             = @ctinValidar
                                   ,@pintTransacao        = @pintTransacaoExtCx
 
    IF @@ERROR <> 0 OR @intRetCode <> 0 
        RETURN 1    
 
	IF @ptinAcao = @ctinValidar 
		RETURN 0 
END
 
-- Recuperar Natureza Historico --------------------------------------------------
SELECT @chrNatureza  = hst_natureza
  FROM tbl_historico
 WHERE hst_cod_prod_hist = @cchrProdCCOR
   AND hst_cod_hist      = @chrHistorico
IF @@rowcount = 0
BEGIN
    RAISERROR('Historico Inexistente',11,1) WITH SETERROR
    RETURN 1
END
 
-- Iniciar Transacao -------------------------------------------------------------
IF @@TRANCOUNT = 0
BEGIN
    BEGIN TRANSACTION
    SELECT @bitTrancount = 1
END
 
-- Registrar ------------------------------------------------------------------------
IF @ptinAcao & @ctinRegistrar = @ctinRegistrar
BEGIN
    --INFORMAÇÃO COMPLEMENTAR EXTRATO   
    IF @pvchInfoExtrato = '' AND @ptinCanal NOT IN (1, 3, 4, 5)
    BEGIN
        SELECT @pvchInfoExtrato = SUBSTRING(vchLog, 402, 40)
          FROM eventotransacao
         WHERE smlBanco     = 37
           AND smlAgencia   = @psmlAgencia1 
           AND tinPosto     = @ptinPosto1 
           AND datContabil  = @pdatContabil 
           AND intNSUGrupo  = @pintNSUGrupo1 
           AND intTransacao IN (2140000, 9050000)
           AND numDinheiro  = @pnumValor
        SET @pvchInfoExtrato = ISNULL(@pvchInfoExtrato, '')
    END
 
    SELECT @pvchLog  = '0' + @chrDocumento	-- Numero do Documento
               		       + RIGHT(CONVERT(CHAR(16), CONVERT(NUMERIC, @pnumValor * 100) + 1000000000000000), 15) -- Valor
                           + '00'			    -- Alinea (nao utilizado)
                           + '000'              -- Banco  (nao utilizado)
              		       + @chrContaAg  		-- Agencia da Conta
              		       + dbo.fcx_FV('N', @pchrConvenio, 9) -- Convenio Boleto de Cobranca  
                           + dbo.fcx_FV('A', @pvchJustificativa, 250)
                           + dbo.fcx_FV('A', '', 110)										    --Filler (291, 110)
                           + dbo.fcx_FV('A', @pvchInfoExtrato, 40)							    --Informações do Extrato (402, 40)
 
    -- Provisorio !!! Enquanto houver compatibilidade com SPA antigo -------------------
    SELECT @intTransacao = CASE @pintTransacao 
                                WHEN @cintTRANS_1_ExtraCaixa
                                THEN CASE WHEN EXISTS (SELECT * FROM tbl_historico
 						                                WHERE hst_cod_prod_hist = '0001'
   							                              AND hst_cod_hist      = @chrHistorico
                                                          AND hst_natureza      = 'D')
                                          THEN @cintTRANS_0_ExtraCaixaDB
      				                      ELSE @cintTRANS_0_ExtraCaixaCR
                                      END
                                ELSE @pintTransacao
                            END
    ------------------------------------------------------------------------------------
    IF @chrHistorico = '1707' --TRANSFERÊNCIA DE CUSTÓDIA DE TERCEIROS
        SET @intTransacao = 5060000
 
      EXEC @intRetCode = spx_Log2  
                                @pchrOperador       = @pchrOperador
			                   ,@pchrSupervisor     = @pchrSupervisor
			                   ,@pchrEstacao        = @pchrEstacao
			                   ,@ptinCanal	        = @ptinCanal
			                   ,@pintTransacao      = @intTransacao
			                   ,@pchrTransacaoTipo  = @pchrTransacaoTipo
			                   ,@pdatContabil1      = @pdatContabil1    OUTPUT
			                   ,@psmlAgencia1       = @psmlAgencia1
			                   ,@ptinPosto1	        = @ptinPosto1
			                   ,@pintNSU1           = @pintNSU1         OUTPUT
			                   ,@pintNSUGrupo1      = @pintNSUGrupo1    OUTPUT
			                   ,@pdatContabil2      = @pdatContabil2    OUTPUT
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
--SQL044 BEGIN
                               ,@pvchInfo3          = @pvchCMC7
--SQL044 END
			                   ,@pchrTipoLancamento = @pchrTipoLancamento
			                   ,@pintAutenticacao   = @pintAutenticacao OUTPUT
			                   ,@psmlHistorico      = @psmlHistorico
			                   ,@pintDocumento      = @pintDocumento
			                   ,@pnumDinheiro       = @pnumValor
			                   ,@pnumCheque         = 0
			                   ,@pnumCPMF           = 0
                               ,@psmlContaAg        = @psmlContaAg 
			                   ,@pintConta          = @pintConta
                               ,@pbitFEP            = @pbitFEP 
 
    IF @@ERROR <> 0 OR @intRetCode <> 0
    BEGIN
        IF @bitTrancount = 1 ROLLBACK TRANSACTION
        RETURN 1
    END
    
    IF dbo.fcx_AgenciaFEP() = 1
    BEGIN
        EXEC @intRetCode = dbo.spx_SalvarTrnFinanceiraIBs    @pdatContabil      = @pdatContabil1
                                                            ,@psmlAgencia1      = @psmlAgencia1
                                                            ,@ptinPosto1        = @ptinPosto1
                                                            ,@pchrTransacaoTipo = @pchrTransacaoTipo
                                                            ,@pintNSUGrupo      = @pintNSUGrupo1
                                                            ,@ptinEstado0       = @ptinEstado0
                                                            ,@pvchIDLegado      = @pvchIDLegado
        --
        IF @@ERROR <> 0 OR @intRetCode <> 0
        BEGIN
            IF @bitTrancount = 1 ROLLBACK TRANSACTION
            RETURN 1
        END
    END
END
 
-- Executar ----------------------------------------------------------------------
IF @ptinAcao & @ctinExecutar = @ctinExecutar
BEGIN
    IF @chrNatureza = 'D'
    BEGIN
        EXEC @intRetCode = spx_LancamentoProduto 
                                        @pdatContabil         = @pdatContabil
                                       ,@psmlAgencia1         = @psmlAgencia1 
                                       ,@ptinPosto1           = @ptinPosto1
                                       ,@pintNSU              = @pintNSU1  
                                       ,@psmlAgencia2         = @psmlAgencia2
                                       ,@ptinPosto2           = @ptinPosto2
                                       ,@psmlProduto          = @cchrProdCCOR               
                                       ,@psmlContaAg          = @psmlContaAg
                                       ,@pnumConta            = @pintConta
                                       ,@psmlHistorico        = @psmlHistorico
                                       ,@pnumValor            = @pnumValor
                                       ,@ptinAcao             = @ptinAcao
                                       ,@pintDocumento        = @pintDocumento
                                       ,@pbitForcarLancamento = @bitForcarLancamento
                                       ,@ptinSaldoValidar     = @ptinSaldoValidar
                                       ,@ptinCanal            = @ptinCanal     
        IF @@ERROR <> 0 OR @intRetCode <> 0
        BEGIN
            IF @bitTrancount = 1 ROLLBACK TRANSACTION
            RETURN 1
        END
    END
END
-- Confirmar ----------------------------------------------------------------------
IF @ptinAcao & @ctinConfirmar = @ctinConfirmar
BEGIN
    IF @chrNatureza = 'C'
    BEGIN
        EXEC @intRetCode = spx_LancamentoProduto 
                                        @pdatContabil         = @pdatContabil
                                       ,@psmlAgencia1         = @psmlAgencia1 
                                       ,@ptinPosto1           = @ptinPosto1
                                       ,@pintNSU              = @pintNSU1  
                                       ,@psmlAgencia2         = @psmlAgencia2
                                       ,@ptinPosto2           = @ptinPosto2
                                       ,@psmlProduto          = @cchrProdCCOR               
                                       ,@psmlContaAg          = @psmlContaAg
                                       ,@pnumConta            = @pintConta
                                       ,@psmlHistorico        = @psmlHistorico
                                       ,@pnumValor            = @pnumValor
                                       ,@ptinAcao             = @ptinAcao
                                       ,@pintDocumento        = @pintDocumento
                                       ,@ptinCanal            = @ptinCanal     
        IF @@ERROR <> 0 OR @intRetCode <> 0
        BEGIN
            IF @bitTrancount = 1 ROLLBACK TRANSACTION
            RETURN 1
        END
    END
 
    IF dbo.fcx_AgenciaFEP() = 1
    BEGIN
        --GRAVA PARAMETROS DE ENTRADA
        EXEC @intRetCode = dbo.spx_LancCCOR_BIND @pchrOperador          = @pchrOperador                             
                                                ,@pchrSupervisor        = @pchrSupervisor                           
                                                ,@pchrEstacao           = @pchrEstacao                              
                                                ,@ptinCanal             = @ptinCanal                                
                                                ,@pintTransacao         = @pintTransacao                            
                                                ,@pchrTransacaoTipo     = @pchrTransacaoTipo                        
                                                ,@pdatContabil1         = @pdatContabil1                            
                                                ,@psmlAgencia1          = @psmlAgencia1                             
                                                ,@ptinPosto1		    = @ptinPosto1		  	                  
                                                ,@pintNSU1              = @pintNSU1                                 
                                                ,@pintNSUGrupo1         = @pintNSUGrupo1                            
                                                ,@pdatContabil2         = @pdatContabil2                            
                                                ,@psmlAgencia2          = @psmlAgencia2                             
                                                ,@ptinPosto2      	    = @ptinPosto2      		                 
                                                ,@pvchLog               = @pvchLog                                  
                                                ,@pintAutenticacao      = @pintAutenticacao                         
                                                ,@pbitLocal             = @pbitLocal                                
                                                ,@ptinAcao              = @ptinAcao                                 
                                                ,@ptinEstado0           = @ptinEstado0                              
                                                ,@ptinEstado1           = @ptinEstado1                              
                                                ,@ptinReplicacao        = @ptinReplicacao                           
                                                ,@pdatContabil          = @pdatContabil                             
                                                ,@pintNSUUltimo         = @pintNSUUltimo                            
                                                ,@pvchAreaSPA           = @pvchAreaSPA                              
                                                ,@pvchAreaUsuario	    = @pvchAreaUsuario		                 
                                                ,@psmlContaAg           = @psmlContaAg                              
                                                ,@pintConta             = @pintConta                                
                                                ,@pchrTipoLancamento    = @pchrTipoLancamento		     	     
                                                ,@psmlHistorico         = @psmlHistorico                            
                                                ,@pintDocumento         = @pintDocumento                            
                                                ,@pnumValor             = @pnumValor                                
                                                ,@ptinSaldoValidar      = @ptinSaldoValidar                         
                                                ,@pvchCMC7              = @pvchCMC7                                 
                                                ,@pbitFEP               = @pbitFEP                                  
                                                ,@pchrConvenio		    = @pchrConvenio					 		 
                                                ,@pvchJustificativa     = @pvchJustificativa                        
                                                ,@pvchIDLegado          = @pvchIDLegado                             
                                                ,@pvchInfoExtrato       = @pvchInfoExtrato                          
    END
END
-- Cancelar ----------------------------------------------------------------------
IF @ptinAcao & @ctinCancelar = @ctinCancelar
BEGIN
    IF    @ptinEstado0    = @ctinConfirmada
       OR @chrNatureza    = 'D'
    BEGIN
        EXEC @intRetCode = spx_LancamentoProduto 
                                        @pdatContabil         = @pdatContabil
                                       ,@psmlAgencia1         = @psmlAgencia1 
                                       ,@ptinPosto1           = @ptinPosto1
                                       ,@pintNSU              = @pintNSU1  
                                       ,@psmlAgencia2         = @psmlAgencia2
                                       ,@ptinPosto2           = @ptinPosto2
                                       ,@psmlProduto          = @cchrProdCCOR               
                                       ,@psmlContaAg          = @psmlContaAg
                                       ,@pnumConta            = @pintConta
                                       ,@psmlHistorico        = @psmlHistorico
                                       ,@pnumValor            = @pnumValor
                                       ,@pbitForcarLancamento = 1
            			    	       ,@ptinAcao             = @ptinAcao
			                	       ,@pintDocumento        = @pintDocumento
                                       ,@ptinCanal            = @ptinCanal     
        IF @@ERROR <> 0 OR @intRetCode <> 0
        BEGIN
            IF @bitTrancount = 1 ROLLBACK TRANSACTION
            RETURN 1
        END
    END
END
 
IF @bitTrancount = 1 COMMIT TRANSACTION
RETURN 0
 
GO
 
GRANT EXECUTE ON spa_lancccor TO rm_consig
GO
