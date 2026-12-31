# AceSync

**Uma central Windows para espelhamento de tela, controle de dispositivos e testes assistidos por IA.**

[![Testes de contrato](https://github.com/SrMarquini/AceSync/actions/workflows/contract.yml/badge.svg)](https://github.com/SrMarquini/AceSync/actions/workflows/contract.yml)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-176555)](LICENSE)

O **AceSync Estúdio 0.5.1** é um cliente Windows x64 com prévia real do iPhone 16 por USB e modo de simulação offline. Para o aparelho físico, inicie o espelhamento no Mirract com a API local habilitada. O controle manual exige uma rota de entrada já preparada. Em observação, a prévia direta por GPU se aproximou de 60 FPS entregues no ensaio local. O controle manual e a gravação silenciosa usam a rota PNG. [Configuração, métricas e ajuste de áudio](docs/05e-video.md).

[Guia do iPhone e integração com agentes](docs/05-iphone.md) · [Compilar para Windows](docs/04-windows.md) · [Skill opcional](integrations/codex/acesync/SKILL.md)

O [protótipo web](prototype/index.html) permanece disponível para experimentar a interface no navegador.

![Estúdio AceSync com prévia simulada de um iPhone e painel de controle](design/studio.png)

Explore a [identidade visual](DESIGN.md) e o [Design System interativo](design/index.html).

## Por que separar imagem e controle?

Um iPhone pode transmitir a tela por USB enquanto recebe comandos por Wi-Fi. Se o usuário trocar o aparelho ou girar a tela, um clique calculado sobre a imagem antiga pode atingir outro alvo. O contrato demonstra quando a central deve recusar esse comando e como evitar repetir uma colagem cujo resultado ainda é desconhecido.

## Experimente em menos de um minuto

Com Git e Python 3.11 ou superior, execute em qualquer sistema com Python disponível.

```sh
git clone https://github.com/SrMarquini/AceSync.git
cd AceSync
python -B -m unittest discover -s tests -v
```

Os oito testes usam [uma sessão fictícia](contracts/session.json). Não precisam de telefone, conexão de rede após o clone, credenciais ou bibliotecas externas.

## Roteiro

| Etapa | Escopo | Estado |
|---|---|---|
| 00–02 | [Inventário](docs/00-inventario.md), [produto](docs/01-produto.md), [arquitetura](docs/02-arquitetura.md) e contrato | Disponíveis |
| 03 | Identidade, Design System e protótipo web | Disponíveis |
| 04 | [Painel nativo Windows e simulador](docs/04-windows.md) | Disponível |
| 05 | [Adaptador iPhone 16 e convivência com o MCP](docs/05-iphone.md) | Prévia com testes físicos parciais |
| 05E | [Prévia direta por GPU com retorno automático a PNG](docs/05e-video.md) | Ensaio físico parcial |
| 06–08 | Android, MCP unificado e automação supervisionada | Planejadas |
| 09–13 | Projeção reversa, monitor estendido, acesso remoto e distribuição | Em investigação |

## Como contribuir

Comece pelo [guia de contribuição](CONTRIBUTING.md). Boas primeiras contribuições incluem cenários de reconexão, rotação e acessibilidade do painel. Para discutir uma ideia, [abra uma issue](https://github.com/SrMarquini/AceSync/issues/new). Para comunicar falhas de segurança, consulte [SECURITY.md](SECURITY.md).

## Licença e identidade

As fontes de terceiros seguem a SIL OFL 1.1, conforme [documentação visual](DESIGN.md). O conteúdo original do AceSync é distribuído sob a [licença MIT](LICENSE). Veja o [inventário de dependências](docs/02-licencas.md) antes de propor a inclusão de software de terceiros.

Projeto independente de SrMarquini, sem vínculo com o aplicativo de tênis de mesmo nome ou com os projetos de terceiros citados na documentação.
