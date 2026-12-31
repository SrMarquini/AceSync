# AceSync · identidade e interface

A marca nasceu do [portfólio CodeAce](https://codeace.netlify.app/). No [símbolo original](https://codeace.netlify.app/assets/img/logo/logo-puro.svg), o ás de espadas combina programação e mágica. A nova silhueta tem duas setas em sentidos opostos. A de cima traz a imagem, a de baixo devolve os comandos. O verso da carta e a tela fictícia usam o mesmo desenho de linhas douradas.

## Abrir a demonstração

Abra [prototype/index.html](prototype/index.html) no navegador depois de baixar o repositório. A assinatura no topo leva ao [guia interativo](design/index.html). Não há dependências de execução externas. Os dados de sessão são fictícios e o histórico dura até recarregar. Os controles simulam mudanças de estado sem gravar áudio, controlar o aparelho ou chamar a API local.

## Aplicação do símbolo

| Arquivo | Uso |
|---|---|
| [acesync.svg](design/acesync.svg) | Assinatura horizontal sobre preto fosco |
| [acesync-light.svg](design/acesync-light.svg) | Assinatura com ouro escurecido para fundo claro |
| [ace.svg](design/ace.svg) | Símbolo dourado isolado |
| [ace-mono.svg](design/ace-mono.svg) | Impressão monocromática ou fundo dourado |
| [icon.svg](design/icon.svg) | Ícone com base escura e cantos arredondados |

Reserve 25% da altura do símbolo em cada direção. Use a assinatura a partir de 112 px e o símbolo sozinho preferencialmente a partir de 24 px. Não distorça o naipe nem aplique sombras às setas. As assinaturas contêm contornos vetoriais das letras.

## Sistema visual

A referência cromática é o [tema matte gold da CodeAce](https://codeace.netlify.app/assets/css/theme-matte-gold.css). Os tokens CSS são a fonte de verdade do protótipo em [design/tokens.css](design/tokens.css).

| Papel | Cor | Aplicação |
|---|---|---|
| Base e superfície | #0F0F0F e #1A1A1A | Fundo, navegação, agrupamentos |
| Ouro | #D4AF37 | Ação principal com texto escuro e símbolo |
| Luz e bronze | #E4C96F e #A3821E | Foco e detalhes. Evitar bronze em texto pequeno |
| Texto | #E0E0E0 e #9A9A9A | Conteúdo e dados secundários |
| Estado | #76DAB0 e #FF9891 | Conexão e gravação com apoio de rótulos |

Kanit Medium na assinatura. Space Grotesk em títulos, corpo e controles. Consolas ou monoespaçada local para relógios. Títulos de 30, 21 e 16 px, corpo de 15 px, controles de 13 a 14 px. Espaçamentos em escala de 4 px e raios de 8, 12 e 18 px. Fontes latinas locais com [licença Kanit](design/fonts/kanit-OFL.txt) e [licença Space Grotesk](design/fonts/spacegrotesk-OFL.txt), obtidas pelo Google Fonts.

## Regras de interação

- À esquerda, escolher uma fonte. No centro, conferir imagem, áudio, orientação e gravação. À direita, distinguir transporte da imagem, canal de entrada, controlador e prazo.
- Iniciar em observação. Autorizar o agente por 60 segundos com confirmação. Retomar imediatamente encerra a autorização. Ao expirar, voltar a observar.
- Girar a tela revoga o controle simulado. Troca de aparelho, desconexão e perda do motor encerram a sessão anterior. Em Ajustes, reproduzir os estados de falha.
- Até 950 px a navegação vira uma faixa. Até 720 px o painel de sessão segue a prévia. Esc restaura a prévia ampliada. Foco visível e movimento reduzido respeitam preferências do sistema.
- Na fase Windows, manter identificação da simulação, distinguir dados ausentes de zero, mostrar retomada mesmo em modo ampliado e validar teclado, leitor de tela, escala de DPI e latência em hardware real.

## Ensaio manual

1. Selecione Pixel 9, alterne para Manual e gire a tela. Confira a resolução invertida e o retorno a Observar.
2. Autorize o Codex, retome o controle e repita deixando o prazo expirar.
3. Inicie uma gravação simulada e provoque perda de conexão em Ajustes. Confira se o painel bloqueia a entrada.
4. Reconecte, consulte Atividade e verifique que recarregar remove o histórico.
5. Passe pelo guia com teclado, confira as variantes e volte ao estúdio.
