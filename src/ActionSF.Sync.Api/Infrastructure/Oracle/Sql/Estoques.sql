select distinct EMBV.EMBALAGEM_VENDA_ID CodigoProduto,
       (CASE :EXIBIR_ESTOQUE
             WHEN 'Nao' THEN '0'
             WHEN 'Sim' THEN
                        TO_CHAR(trunc(decode(EMBV.EMBV_FAT_CONVERSAO,
                                     0,
                                     fnc_calcula_estoque_pocket((select nvl(UNEM_ESTOQUE_COMP_ID,
                                                                           param_venda_id)
                                                                  from PARAM_VENDA
                                                                 where PARAM_VENDA_ID =
                                                                       UE.UNIDADE_EMPRESARIAL_ID),
                                                                PRDT.PRODUTO_ID,
                                                                'DISPONIVEL'),
                                     fnc_calcula_estoque_pocket((select nvl(UNEM_ESTOQUE_COMP_ID,
                                                                           param_venda_id)
                                                                  from PARAM_VENDA
                                                                 where PARAM_VENDA_ID =
                                                                       UE.UNIDADE_EMPRESARIAL_ID),
                                                                PRDT.PRODUTO_ID,
                                                                'DISPONIVEL') /
                                     EMBV.EMBV_FAT_CONVERSAO)
                              )) END) Qtde,
       UE.UNIDADE_EMPRESARIAL_ID UNIDADE_EMPRESARIAL_ID
  from PRODUTO PRDT,
       PARAM_PRODUTO PRPR,
       SITUACAO_PRODUTO SITU,
       UNIDADE_PRODUTO UNPR,
       (select UNIDADE_PRODUTO_ID UNIDADE_MENOR_ID,
               UNPR_DESCRICAO     UNIDADE_MENOR
          from UNIDADE_PRODUTO) UNIDADE_MENOR_PRODUTO,
       EMBALAGEM_VENDA EMBV,
       DEPARTAMENTO_PRODUTO DPTO,
       SECAO_PRODUTO SCAO,
       CATEGORIA_PRODUTO CATG,
       SUBCATEGORIA_PRODUTO SBCA,
       TRIBUTACAO_FISCAL TRFC,
       PARCEIRO PRCR,
       CEP,
       REGIAO_VENDA RGVN,
       PRECO_VENDA PRVD,
       RELAC_VEND_RGVN RELC,
       CIDADE CDDE,
       UNIDADE_EMPRESARIAL UE,
       SUPERVISOR SUPV,
       (select vd.* from vendedor vd
         where (:SUPERVISOR_ID = :VENDEDOR_ID and vd.supervisor_id = :SUPERVISOR_ID)
            or (:SUPERVISOR_ID <> :VENDEDOR_ID and vd.vendedor_id = :VENDEDOR_ID)) VEND,
       TABELA_PRECO TBPR
 where PRPR.PRODUTO_ID = PRDT.PRODUTO_ID
   and SITU.SITUACAO_PRODUTO_ID(+) = PRPR.SITUACAO_PRODUTO_ID
   and not nvl(SITU.SITU_DESCRICAO, ' ') in
        ('FORA DO LIVRO', 'PROIBIDA A VENDA')
   and PRPR.UNIDADE_EMPRESARIAL_ID(+) = UE.UNIDADE_EMPRESARIAL_ID
   and EMBV.PRODUTO_ID = PRDT.PRODUTO_ID
   and UNPR.UNIDADE_PRODUTO_ID(+) = EMBV.UNIDADE_PRODUTO_ID
   and PRDT.UNIDADE_MENOR_ID =
       UNIDADE_MENOR_PRODUTO.UNIDADE_MENOR_ID(+)
   and PRDT.SUBCATEGORIA_PRODUTO_ID =
       SBCA.SUBCATEGORIA_PRODUTO_ID(+)
   and SBCA.CATEGORIA_PRODUTO_ID = CATG.CATEGORIA_PRODUTO_ID(+)
   and CATG.SECAO_PRODUTO_ID = SCAO.SECAO_PRODUTO_ID(+)
   and SCAO.DEPARTAMENTO_PRODUTO_ID =
       DPTO.DEPARTAMENTO_PRODUTO_ID(+)
   and TRFC.TRIBUTACAO_FISCAL_ID = PRPR.TRIBUTACAO_FISCAL_ID
   and PRCR.PARCEIRO_ID = UE.UNIDADE_EMPRESARIAL_ID
   and CEP.CEP_ID = PRCR.CEP_ID
   and CDDE.CIDADE_ID = CEP.CIDADE_ID
   and rtrim(PRDT.STATUS) = 'Ativo'
   and rtrim(EMBV.STATUS) = 'Ativo'
   and EMBV.EMBALAGEM_VENDA_ID = PRVD.EMBALAGEM_VENDA_ID
   and PRVD.UNIDADE_EMPRESARIAL_ID = UE.UNIDADE_EMPRESARIAL_ID
   and PRVD.TABELA_PRECO_ID = TBPR.TABELA_PRECO_ID
   and TBPR.REGIAO_VENDA_ID = RGVN.REGIAO_VENDA_ID
   and RGVN.REGIAO_VENDA_ID = RELC.REGIAO_VENDA_ID
   and RELC.VENDEDOR_ID = VEND.VENDEDOR_ID
   and RGVN.UNIDADE_EMPRESARIAL_ID = UE.UNIDADE_EMPRESARIAL_ID
   and SUPV.SUPERVISOR_ID = VEND.SUPERVISOR_ID
   and (select count(1)
          from EXCECAO_PROD_VENDEDOR
         where VENDEDOR_ID = VEND.VENDEDOR_ID
           and FABRICANTE_ID = PRDT.FABRICANTE_ID
           and (SECAO_PRODUTO_ID = SCAO.SECAO_PRODUTO_ID or
               SECAO_PRODUTO_ID is null)) = 0
   and ( (:COM_ESTOQUE = 'Sim' AND
       ((PRDT.PRDT_INDICADOR_PROD_DIFER in
       ('Conjunto Normal', 'Conjunto Peso/Medida') and
       nvl(PRDT.PRDT_CONJUNTO_ABERTO, 'Nao') = 'Sim' and
       FNC_ESTOQUE_DISP_CONJ_ABERTO(UE.UNIDADE_EMPRESARIAL_ID,
                                        PRDT.PRODUTO_ID) = 'SIM') or
       (PRDT.PRDT_INDICADOR_PROD_DIFER in
       ('Conjunto Normal', 'Conjunto Peso/Medida') and
       nvl(PRDT.PRDT_CONJUNTO_ABERTO, 'Nao') = 'Nao' and
       FNC_ESTOQUE_DISPONIVEL_FV(PRDT.PRODUTO_ID,
                                     EMBV.EMBALAGEM_VENDA_ID,
                                     UE.UNIDADE_EMPRESARIAL_ID) > 0) or
       (not PRDT_INDICADOR_PROD_DIFER in
        ('Conjunto Normal', 'Conjunto Peso/Medida') and
       FNC_ESTOQUE_DISPONIVEL_FV(PRDT.PRODUTO_ID,
                                     EMBV.EMBALAGEM_VENDA_ID,
                                     UE.UNIDADE_EMPRESARIAL_ID) > 0))) or
       (:COM_ESTOQUE = 'Nao') or
       (:APLICAR_CONTROLE_VFE = 'Sim' AND
       ((select count(1)
             from ITEM_MOVI_ESTOQUE
            where MOVIMENTO_ESTOQUE_ID in
                  (SELECT ME.MOVIMENTO_ESTOQUE_ID
                     FROM ITEM_CONTROLE_VFE IC,
                          PEDIDO_SAIDA      PS,
                          PEDIDO_FATURADO   PF,
                          MOVIMENTO_ESTOQUE ME
                    WHERE IC.CONTROLE_VFE_ID = :CONTROLE_VFE_ID
                      AND IC.PEDIDO_SAIDA_ID = PS.PEDIDO_SAIDA_ID
                      AND PS.PEDIDO_SAIDA_ID = PF.PEDIDO_SAIDA_ID(+)
                      AND ME.MOVI_TABELA_RELATIVA_PED(+) =
                          'PEDIDO_FATURADO'
                      AND ME.MOVI_CAMPO_RELATIVO_PED_ID(+) =
                          PF.PEDIDO_FATURADO_ID)
              and PRODUTO_ID = PRDT.PRODUTO_ID) > 0 or
       (select count(1)
             from ITEM_MOVI_ESTOQUE I, CONTROLE_SERIE_PRODUTO C
            where C.ITEM_MOVI_ESTOQUE_ID = I.ITEM_MOVI_ESTOQUE_ID
              and I.PRODUTO_ID = PRDT.PRODUTO_ID
              and C.CTSP_NOTA_NAO_FATURADA is not null
              and C.CTSP_NOTA_NAO_FATURADA > 0) > 0)))
   and rtrim(SBCA.SBCA_TP_CONTROLE) <> 'Consumo'
   and PRDT.PRDT_INDICADOR_PROD_DIFER NOT IN
       ('Componente de Conjunto',
        'Materia-Prima',
        'Materia-Prima Acessória',
        'Deriva Outros Produtos',
        'Componente Materia-Prima')
