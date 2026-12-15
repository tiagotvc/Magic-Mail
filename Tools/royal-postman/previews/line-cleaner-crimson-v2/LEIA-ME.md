# Magic Mail · Line Cleaner

O tubo tem 70% do comprimento inicial. Os anéis e as pontas mantêm suas dimensões. O modelo do Meshy serviu de referência de proporção. O desenho animado é uma reconstrução com geometria de revolução, materiais e iluminação próprios.

## Teste isolado no Unity

1. Em uma cena de teste de um projeto Unity 2D, copie a pasta CrimsonPreview do ZIP para Assets.
2. Crie um objeto vazio diante da câmera com rotação zero e adicione CrimsonLineSprite. O componente inclui um SpriteRenderer automaticamente.
3. Em Play, alterne Center entre Liquido e Nucleo e Direction entre Horizontal e Vertical. Speed 1 corresponde a 30 quadros por segundo e 0 pausa.
4. Use as texturas como Default, sRGB, alpha do arquivo, Alpha Is Transparency, bilinear, sem mipmaps, Max Size 2048. Para avaliar a fidelidade, use Compression None.

Cada atlas contém 8 × 8 quadros RGBA de 256 px, começando no alto à esquerda, em linhas da esquerda para a direita. O ciclo tem 64 quadros. A luz e os reflexos já estão nos sprites. O desenho vertical possui iluminação e gravidade próprias.

O componente é independente. A peça atual do Magic Mail já gira a arte para a horizontal em LineV2Orientation e controla os sprites em LineV2Entry. A instalação definitiva precisa selecionar a direção sem acumular a rotação e coordenar o controle do SpriteRenderer. A prévia não substitui esses scripts.

## Reprodução da arte

Na pasta original da prévia em Tools/royal-postman/previews/line-cleaner-crimson-v2, use Python com moderngl, Pillow e imageio-ffmpeg. Rode render.py para os quatro PNGs, export.py para os atlas e o vídeo e compare.py para comparar as versões. O último usa as imagens da pasta irmã line-cleaner-crimson-v1. O parâmetro glassScale em capsule.frag controla apenas o comprimento do vidro.
