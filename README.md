# Александр

## Преобразование в PDF

* Преобразовать в twee:

  ```bash
  ./convert.fsx
  ```

### Вручную

* Перейти на страницу [Import Game](https://gordianbook.art/load-json)
* Импортировать `Александр-A4P.twee` (или `Александр-A5.twee`)
* Нажать кнопку "Import" (если требуется)
* Перейти на страницу [Export Gamebook PDF](https://gordianbook.art/pdf)
* Сохранить документ

### Автоматически (скрипт)

```bash
./upload-to-gordian.fsx                # -> Александр-gordian.pdf (из Александр-A4P.twee)
./upload-to-gordian.fsx Александр-A5.twee out-a5.pdf
```
