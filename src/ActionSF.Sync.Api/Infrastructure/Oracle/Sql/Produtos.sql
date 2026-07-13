select EMBV.EMBALAGEM_VENDA_ID CodigoProduto,
       (substr(trim(NVL(fnc_retira_caracter('MOBILE',PRDT.PRDT_DESCRICAO),PRDT.PRDT_DESCRICAO)), 1, 80) || '-' ||
       UNPR.UNPR_SIGLA) Descricao,
       UNPR.UNPR_SIGLA SIGLA_EMPRESA,
       decode(PRDT.PRDT_INDICADOR_PROD_DIFER,
              'Peso ou Medida',
              'S',
              'N') Diferenciado,
       PRDT.PRDT_QTDE_EMB_MOVIMENT QtdIdeal,
       UNPR.UNPR_DESCRICAO EmbalagemMaior,
       EMBV.EMBV_FTR_CALCULO_PRC_UNIT QtdNaEmbalagem,
       UNIDADE_MENOR_PRODUTO.UNIDADE_MENOR EmbalagemMenor,
       UNIDADE_CONF_PRODUTO.UNIDADE_MENOR UnidadeConferencia,
       PRDT.PRDT_FAT_CONV_MOVIMENT FatorConversaoConferencia,
       (SELECT DISTINCT EC.EMBC_COD_FORNECEDOR
          FROM EMBALAGEM_COMPRA EC, PARCEIRO PC
         WHERE EC.PRODUTO_ID = PRDT.PRODUTO_ID
           AND EC.PARCEIRO_ID = PC.PARCEIRO_ID
           AND PC.PRCR_FORNECEDOR = 'Sim'
           AND ROWNUM = 1) CodigoCatalogo,
       PRDT.PRDT_CODIGO CodigoMontadora,
       DPTO.DEPARTAMENTO_PRODUTO_ID Departamento_ID,
       SCAO.SECAO_PRODUTO_ID Secao_ID,
       CATG.CATEGORIA_PRODUTO_ID Categoria_ID,
       SBCA.SUBCATEGORIA_PRODUTO_ID Subcategoria_ID,
       DPTO.DEPARTAMENTO_PRODUTO_ID GrupoProdutos,
       'S' AlteraPreco,
       '' DataValidade,
       '' GrupoMargemRentabilidade,
       TRFC.TRFC_CODIGO CodigoTributacaoFiscal,
       decode((select pp.prpc_calc_rea
                from param_preco pp
               where pp.unidade_origem_id =
                     RELC.UNIDADE_EMPRESARIAL_ID
                 and ROWNUM = 1),
              'Sim',
              NVL((SELECT T.TRFC_PORC_SOMAR_CUSTO_ENT
                    FROM PARAM_PRODUTO     PP,
                         PRODUTO           P,
                         TRIBUTACAO_FISCAL T
                   WHERE PP.PRODUTO_ID = P.PRODUTO_ID
                     AND PP.TRIBUTACAO_FISCAL_ID =
                         T.TRIBUTACAO_FISCAL_ID
                     AND P.STATUS = 'Ativo'
                     AND P.PRODUTO_ID = PRDT.PRODUTO_ID
                     AND PP.UNIDADE_EMPRESARIAL_ID =
                         RELC.UNIDADE_EMPRESARIAL_ID
                     AND ROWNUM = 1),
                  0),
              TRFC.TRFC_ALIQ_ICMS) AliquotaICMS,
       decode(TRFC.TRFC_SITUACAO, 'Tributado', 'S', 'N') TributaICMS,
       nvl((Select distinct RDIC_PORC_REDUCAO_CALCULO ReducaoICMS
          from REDUCAO_ICMS
         where CDRD_CODIGO = PRPR.CODIGO_REDUCAO_SAIDA
           and upper(RDIC_TIPO) = 'SAIDA'
           and ESTADO_ID = CDDE.ESTADO_ID
           and UNIDADE_EMPRESARIAL_ID =
               RELC.UNIDADE_EMPRESARIAL_ID),0) ReducaoICMS,
       nvl((Select SICM.SBIC_PORC_CUST_ENT ICMSRetido
          from SUBST_ICMS SICM
         where SICM.CDST_CODIGO = PRPR.CODIGO_SUBST_SAIDA
           and upper(SICM.SBIC_TIPO) = 'SAIDA'
           and SICM.ESTADO_ID = CDDE.ESTADO_ID
           and UNIDADE_EMPRESARIAL_ID =
               RELC.UNIDADE_EMPRESARIAL_ID),0) ICMSRetido,
       FNC_ESTOQUE_DISPONIVEL_FV(PRDT.PRODUTO_ID, EMBV.EMBALAGEM_VENDA_ID,RELC.UNIDADE_EMPRESARIAL_ID) QtdeEstoque,
       '' GrupoFaturaSeparado,
       (SELECT DISTINCT PC.PRCR_CGC_CPF
          FROM EMBALAGEM_COMPRA EC, PARCEIRO PC
         WHERE EC.PRODUTO_ID = PRDT.PRODUTO_ID
           AND EC.PARCEIRO_ID = PC.PARCEIRO_ID
           AND PC.PRCR_FORNECEDOR = 'Sim'
           AND ROWNUM = 1) CGCFornecedor,
       nvl(EMBV.EMBV_PESO_BRUTO, 0) PesoBruto,
       DECODE(NVL(PRDT.PRDT_IPI_SAIDA, 'Nao'),
              'Sim',
              PRDT.PRDT_TX_IPI,
              0) AliquotaIPI,
       EMBV.embv_cod_barra CodBarras,
       PRPR.CODIGO_SUBST_SAIDA codigoSubstituicao,
       FNC_RETORNA_NACIONALIDADE_PROD(RELC.UNIDADE_EMPRESARIAL_ID, PRDT.PRODUTO_ID) Nacionalidade,
       PRPR.CODIGO_REDUCAO_SAIDA codigoReducao,
       PRDT.PRDT_TEXTO detalheDescricao,
       PRDT.PRODUTO_ID,
       PRDT.PRDT_CLASS_FISCAL classificacaoFiscal,
       RELC.UNIDADE_EMPRESARIAL_ID Unidade_Empresarial_ID
  from PRODUTO PRDT,
       PARAM_PRODUTO PRPR,
       SITUACAO_PRODUTO SITU,
       UNIDADE_PRODUTO UNPR,
       (select UNIDADE_PRODUTO_ID UNIDADE_MENOR_ID,
               UNPR_DESCRICAO     UNIDADE_MENOR
          from UNIDADE_PRODUTO) UNIDADE_MENOR_PRODUTO,
       (select UNIDADE_PRODUTO_ID UNIDADE_MENOR_ID,
               UNPR_DESCRICAO     UNIDADE_MENOR
          from UNIDADE_PRODUTO) UNIDADE_CONF_PRODUTO,
       EMBALAGEM_VENDA EMBV,
       DEPARTAMENTO_PRODUTO DPTO,
       SECAO_PRODUTO SCAO,
       CATEGORIA_PRODUTO CATG,
       SUBCATEGORIA_PRODUTO SBCA,
       TRIBUTACAO_FISCAL TRFC,
       PARCEIRO PRCR,
       CEP,
       CIDADE CDDE,
       VENDEDOR VEND,
       (Select Distinct R.VENDEDOR_ID,
                        RGVN.UNIDADE_EMPRESARIAL_ID
          From RELAC_VEND_RGVN R,
               REGIAO_VENDA RGVN
         Where R.REGIAO_VENDA_ID = RGVN.REGIAO_VENDA_ID) RELC
 where PRPR.PRODUTO_ID = PRDT.PRODUTO_ID
   and SITU.SITUACAO_PRODUTO_ID(+) = PRPR.SITUACAO_PRODUTO_ID
   and not nvl(SITU.SITU_DESCRICAO, ' ') in ('FORA DO LIVRO', 'PROIBIDA A VENDA', 'FURO DE ESTOQUE','ALTERAR PRECO VENDA')
   and PRPR.UNIDADE_EMPRESARIAL_ID(+) = RELC.UNIDADE_EMPRESARIAL_ID
   and EMBV.PRODUTO_ID = PRDT.PRODUTO_ID
   and UNPR.UNIDADE_PRODUTO_ID(+) = EMBV.UNIDADE_PRODUTO_ID
   and PRDT.UNIDADE_MENOR_ID = UNIDADE_MENOR_PRODUTO.UNIDADE_MENOR_ID(+)
   and PRDT.UNIDADE_CONFERENCIA_ID = UNIDADE_CONF_PRODUTO.UNIDADE_MENOR_ID(+)
   and PRDT.SUBCATEGORIA_PRODUTO_ID = SBCA.SUBCATEGORIA_PRODUTO_ID(+)
   and SBCA.CATEGORIA_PRODUTO_ID = CATG.CATEGORIA_PRODUTO_ID(+)
   and CATG.SECAO_PRODUTO_ID = SCAO.SECAO_PRODUTO_ID(+)
   and SCAO.DEPARTAMENTO_PRODUTO_ID = DPTO.DEPARTAMENTO_PRODUTO_ID(+)
   and TRFC.TRIBUTACAO_FISCAL_ID = PRPR.TRIBUTACAO_FISCAL_ID
   and PRCR.PARCEIRO_ID = RELC.UNIDADE_EMPRESARIAL_ID
   and CEP.CEP_ID = PRCR.CEP_ID
   and CDDE.CIDADE_ID = CEP.CIDADE_ID
   and rtrim(PRDT.STATUS) = 'Ativo'
   and rtrim(EMBV.STATUS) = 'Ativo'
   and RELC.VENDEDOR_ID = VEND.VENDEDOR_ID
   and (VEND.VENDEDOR_ID like :VENDEDOR_ID and VEND.SUPERVISOR_ID like :SUPERVISOR_ID)
   and ( (:COM_ESTOQUE = 'Sim' AND
         ( (PRDT.PRDT_INDICADOR_PROD_DIFER in ('Conjunto Normal', 'Conjunto Peso/Medida') and nvl(PRDT.PRDT_CONJUNTO_ABERTO, 'Nao') = 'Sim' and FNC_ESTOQUE_DISP_CONJ_ABERTO(RELC.UNIDADE_EMPRESARIAL_ID, PRDT.PRODUTO_ID) = 'SIM') or
           (PRDT.PRDT_INDICADOR_PROD_DIFER in ('Conjunto Normal', 'Conjunto Peso/Medida') and nvl(PRDT.PRDT_CONJUNTO_ABERTO, 'Nao') = 'Nao' and FNC_ESTOQUE_DISPONIVEL_FV(PRDT.PRODUTO_ID, EMBV.EMBALAGEM_VENDA_ID,RELC.UNIDADE_EMPRESARIAL_ID) > 0) or
           (not PRDT_INDICADOR_PROD_DIFER  in ('Conjunto Normal', 'Conjunto Peso/Medida') and FNC_ESTOQUE_DISPONIVEL_FV(PRDT.PRODUTO_ID,EMBV.EMBALAGEM_VENDA_ID,RELC.UNIDADE_EMPRESARIAL_ID) > 0) ) ) or
         (:COM_ESTOQUE = 'Nao') )
   and rtrim(SBCA.SBCA_TP_CONTROLE) <> 'Consumo'
   and nvl(EMBV_BLQ_ENVIO_POCKET, 'Nao') = 'Nao'
   and PRDT.PRDT_INDICADOR_PROD_DIFER NOT IN
       ('Componente de Conjunto',
        'Materia-Prima',
        'Materia-Prima Acessória',
        'Deriva Outros Produtos',
        'Componente Materia-Prima')
