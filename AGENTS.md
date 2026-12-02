# Regras do Projeto — Behind Memories (Projeto-rac)

## 1. Sempre Fazer Commit Local ao Concluir Qualquer Ação
- Ao finalizar **qualquer** tarefa, correção, ajuste de cena (`Game.unity`), importação de asset ou alteração de código, **sempre crie um commit local no Git** com uma mensagem clara descrevendo o que foi feito.
- Antes de alterações arriscadas ou grandes em cenas Unity (`.unity`), verifique se há mudanças pendentes e faça um commit de checkpoint antes de prosseguir.
- **Não faça `git push`** automaticamente, a menos que o usuário peça explicitamente.
- **Ambiente Windows (Git no PATH)**: caso `git` não seja encontrado diretamente no PowerShell, localize e use o executável do GitHub Desktop:
  `Get-Item "$env:LOCALAPPDATA\GitHubDesktop\app-*\resources\app\git\cmd\git.exe" | Sort-Object FullName -Descending | Select-Object -First 1`
- Antes de commitar, exclua arquivos temporários de teste/recuperação (ex.: `_TempRecovery_*.unity`) e confirme `0` erros no console do Unity quando a tarefa envolver scripts ou cena.

## 2. Preservação de Objetos em Cenas Unity (`Game.unity`)
- **Nunca** execute builders destrutivos (`DestroyImmediate` no root) sobre grupos que já contenham móveis, chaves ou ajustes manuais do usuário (ex.: `MansionLoot`, `MansionProps_Test`, `Mansion_CandleLighting`, `Mansion_LibraryPuzzle`).
- Prefira sempre **edições cirúrgicas in-place** nos componentes/objetos-alvo, preservando todos os filhos e posições existentes na cena.
