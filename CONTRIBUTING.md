# Contribuir com o AceSync

Para mudanças de arquitetura, comece com uma issue descrevendo o problema e o resultado esperado. Para pequenas correções, envie um pull request diretamente.

1. Faça um fork, crie uma branch a partir de main e mantenha um objetivo por alteração.
2. Use dados fictícios e inclua um teste que reproduza o comportamento pretendido.
3. Execute `python -B -m unittest discover -s tests -v` e `git diff --check`.
4. No pull request, explique o problema, a solução e os testes. Identifique separadamente simulação e validação em aparelhos reais.

Não envie capturas pessoais, tokens, chaves, IDs físicos, arquivos de pareamento ou binários. Ao sugerir uma biblioteca, informe versão, origem e licença. Só contribua com material que você tem direito de oferecer sob a licença MIT deste repositório.

## Onde começar

- Propor casos de perda de foco ou troca do aplicativo durante uma ação.
- Documentar a experiência de retomar controle pelo teclado.
- Melhorar as mensagens de erro para dispositivos desconectados.

Os exemplos atuais são especificações executáveis. Uma proposta de integração física deve manter os testes offline funcionando.
