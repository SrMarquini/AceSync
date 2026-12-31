# 00 · Ponto de partida e preservação

A criação parte de uma árvore Git vazia. A auditoria anterior de 31/12/2026 permanece em ambiente privado. Os registros abaixo separam o histórico do que foi verificado na inicialização.

| Item | Evidência | Uso proposto |
|---|---|---|
| Mirract | Processo conferido em 1.8.6-pre3, revisão 0f532357. Prévia. | Integração experimental opcional com a instalação já existente |
| Captura e gravação | Histórico físico de 1179 × 2556 por USB, MP4 H.264 com AAC silencioso no Notas | Repetir com vídeo e som de referência. Medir atraso ponta a ponta |
| Controle de iPhone | Acentuação visível em WirelessDirect e WiredDirect. Colar pode depender do usuário. OCR teve falso negativo | Confirmar efeito antes de avançar. Comparar Unicode num campo de teste |
| Mirract MCP | v1 preservada, v2 com 20 ferramentas no último teste. SDK 1.8.5 | Cliente de referência externo. Não alterar servidor, escopos ou chave |
| Skill iphone-testing e Mirract Lab | Ensaios históricos em Chromium e WebKit desktop. Safari físico completo pendente | Reaproveitar o procedimento fora do repositório |
| KeyCast | Referência 3dba64d. Captura e controle Android pelo scrcpy e ADB | Estudar o fluxo, sem importar o código |
| UxPlay | Testado no Windows por Wi-Fi. Perfil de menor resolução perdeu nitidez | Referência opcional. Não iniciar receptor adicional |
| Android, segunda tela, acesso remoto | Sem homologação física do produto | Experimentos posteriores separados |

Os 566 testes locais anteriores pertencem ao Mirract e ao SDK. Não são testes desta central. Nenhuma medição anterior comprova desempenho desta arquitetura.

## Limites operacionais

- Nenhuma gravação de chave, identificador físico, tela, conteúdo do clipboard, vídeo ou configuração de conta no Git. Exemplos usam aliases fictícios.
- Manter externos o monitor USB, o instalador, os drivers, o perfil do Codex, o MCP e a pasta do laboratório. Não assumir a porta do Mirract nem assumir controle de aparelho ao detectar conexão.
- Comparar os hashes locais do servidor antes e depois de experimentos, sem copiar os arquivos.
- Para rollback do planejamento basta trabalhar fora desta pasta. Na futura integração, desligar o adaptador, liberar a sessão e encerrar apenas processos iniciados pela central. Não remover o ambiente anterior.

## Riscos que merecem experimentos

1. A API de comandos não garante vídeo contínuo. Medir captura de janela e acesso ao áudio antes de escolher o transporte.
2. Mudança de orientação invalida coordenadas. Caso a identidade do alvo mude, suspender entradas.
3. Sem Android de referência, a paridade fica em aberto. Testar ao menos um aparelho físico antes de anunciar suporte.
4. Reconexão, teclados, caixa de permissão, temperatura e bloqueio precisam de testes reais, com critérios em 01.
