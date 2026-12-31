# AceSync

**Uma central Windows para espelhamento de tela, controle de dispositivos e testes assistidos por IA.**

[![Testes de contrato](https://github.com/SrMarquini/AceSync/actions/workflows/contract.yml/badge.svg)](https://github.com/SrMarquini/AceSync/actions/workflows/contract.yml)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-176555)](LICENSE)

O AceSync está em fase de projeto. Hoje você pode executar os testes do contrato de sessão e contribuir com os cenários de uso. Ainda não há instalador, interface gráfica ou controle de aparelhos implementado neste repositório.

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
| 03–04 | Painel de sessão e simulador no Windows | Próxima entrega proposta |
| 05–08 | Integrações iOS e Android, MCP e automação supervisionada | Planejadas |
| 09–13 | Projeção reversa, monitor estendido, acesso remoto e distribuição | Em investigação |

## Como contribuir

Comece pelo [guia de contribuição](CONTRIBUTING.md). Boas primeiras contribuições incluem cenários de reconexão, rotação e acessibilidade do painel. Para discutir uma ideia, [abra uma issue](https://github.com/SrMarquini/AceSync/issues/new). Para comunicar falhas de segurança, consulte [SECURITY.md](SECURITY.md).

## Licença e identidade

O conteúdo original do AceSync é distribuído sob a [licença MIT](LICENSE). Veja o [inventário de dependências](docs/02-licencas.md) antes de propor a inclusão de software de terceiros.

Projeto independente de SrMarquini, sem vínculo com o aplicativo de tênis de mesmo nome ou com os projetos de terceiros citados na documentação.
