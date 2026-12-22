// Campanha nova (fases 1 a 100), escrita do zero só com as mecânicas atuais. Cada fase é uma receita desenhada à mão
// (um mapa de letras) e é gravada pelo mesmo caminho do Editor de fases: mesmas regras de pintura, mesmas entradas de
// peça, mesmos objetivos. Antes de gravar, a fase antiga e os objetivos dela são copiados para Backups/.
//
// Dificuldade: fases difíceis em 39, 45, 49, 55, 65, 75, 85 e 95; super difíceis em 59, 69, 79, 89 e 99.
//
// Ordem das mecânicas (uma novidade a cada 10 fases, como no Royal Match): 1 caixa, 4 grama, 11 vaso, 21 colmeia,
// 31 folhagem, 41 caixote colorido, 51 arbusto, 56 portal, 61 runa, 71 slime, 81 armário de poções, 91 bambu.
//
// Letras do mapa:
//   .  peça            -  buraco          g  grama (com peça em cima)
//   c  caixa           d  caixa dupla     C / D  caixa (simples / dupla) sobre grama
//   v  vaso            V  vaso sobre grama
//   h  colmeia         f  folhagem (cobre a peça)
//   Cover(...) é um segundo mapa, do mesmo tamanho, com as coberturas que ficam POR CIMA do que o primeiro mapa
//   pôs na casa: f folhagem, s slime. A cobertura esconde o objetivo; ela só vira objetivo se a fase não tiver outro.
//   R Y G P  caixote colorido (vermelho, amarelo, verde, roxo)
//   B  arbusto (sempre em blocos 2x2)
//   1 2 3 4  entrada de portal, que sai em  w x y z
//   r  runa            s  slime
//   5 6 7 8  armário de poções (vermelho, amarelo, verde, roxo), sempre em blocos 2x2
//   b  bambu (sempre a linha inteira; a máquina fica na última coluna)
//   >  line cleaner (linha)   ^  line cleaner (coluna)   *  dinamite   F  fogos de artifício   M  poção de cores
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RoyalAves.Gameplay;
using SweetSugar.Scripts.Blocks;
using SweetSugar.Scripts.Core;
using SweetSugar.Scripts.Editor;
using SweetSugar.Scripts.Items;
using SweetSugar.Scripts.Level;
using SweetSugar.Scripts.System;
using SweetSugar.Scripts.TargetScripts.TargetEditor;
using SweetSugar.Scripts.TargetScripts.TargetSystem;
using UnityEditor;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    public static class Campaign100Tools
    {
        const string LevelsFolder = "Assets/SweetSugar/Resources/Levels/";
        const string TargetsFolder = LevelsFolder + "Targets/";

        public sealed class Recipe
        {
            public int level, moves, colors = 4, bees;
            public LevelDifficulty difficulty = LevelDifficulty.Normal;
            public string[] rows, cover;
            /// Coberturas por cima do mapa: f folhagem, s slime.
            public Recipe Cover(params string[] map) { cover = map; return this; }
            public char CoverAt(int c, int r) => cover == null ? '.' : cover[r][c];
            public Recipe Hard() { difficulty = LevelDifficulty.Hard; return this; }
            public Recipe Super() { difficulty = LevelDifficulty.SuperHard; return this; }
            /// Quantas abelhas a fase pede (a colmeia solta uma por golpe e não sai do tabuleiro).
            public Recipe Bees(int count) { bees = count; return this; }
        }

        // Fases com a quinta cor (o livro azul). Ficam de fora as de apresentação de mecânica e as que têm runa, que
        // dependem de montar power-up. Com cinco cores as combinações rendem menos, então a fase ganha jogadas.
        static readonly int[] FiveColors = { 25, 28, 32, 35, 38, 39, 43, 47, 49, 52, 55, 57, 59, 72, 76, 78, 83, 86, 89, 92, 96, 98 };
        const int FiveColorsExtraMoves = 2;

        static Recipe L(int level, int moves, params string[] rows) => new Recipe { level = level, moves = moves, rows = rows };

        public static readonly Recipe[] Recipes =
        {
            // ---- 1 a 3: caixas
            L(1, 25,
                ".......",
                ".......",
                ".......",
                "..ccc..",
                "..ccc..",
                ".......",
                "......."),
            L(2, 25,
                "........",
                "........",
                "cc....cc",
                "cc....cc",
                "........",
                "...cc...",
                "...cc..."),
            L(3, 21,
                "--...--",
                "-.....-",
                "..ccc..",
                "..ccc..",
                "..ccc..",
                "-.....-",
                "--...--"),
            // ---- 4 a 10: grama, e caixa com grama
            L(4, 23,
                ".......",
                ".......",
                "..ggg..",
                "..ggg..",
                "..ggg..",
                ".......",
                "......."),
            L(5, 25,
                "........",
                ".gg..gg.",
                ".gg..gg.",
                "........",
                "........",
                ".cc..cc.",
                ".cc..cc.",
                "........"),
            L(6, 21,
                "-.....-",
                ".......",
                ".c.c.c.",
                ".......",
                ".c.c.c.",
                ".......",
                ".c.c.c.",
                "-.....-"),
            L(7, 25,
                "---..---",
                "--....--",
                "-.gggg.-",
                "..gggg..",
                "..gggg..",
                "-.gggg.-",
                "--....--",
                "---..---"),
            L(8, 23,
                ".......",
                ".......",
                ".cdddc.",
                ".cdddc.",
                ".......",
                ".......",
                "......."),
            L(9, 27,
                "........",
                "........",
                "..CCCC..",
                "..CggC..",
                "..CggC..",
                "..CCCC..",
                "........",
                "........"),
            L(10, 23,
                "........",
                "........",
                "..*..*..",
                "........",
                "gggggggg",
                "gggggggg",
                "cccccccc",
                "........"),
            // ---- 11 a 20: vaso, sozinho e depois com caixa e grama
            L(11, 23,
                ".......",
                ".......",
                ".v.v.v.",
                ".......",
                ".v.v.v.",
                ".......",
                "......."),
            L(12, 25,
                "........",
                ".vv..vv.",
                "........",
                "...cc...",
                "...cc...",
                "........",
                ".vv..vv.",
                "........"),
            L(13, 23,
                "-.....-",
                ".......",
                "..VgV..",
                "..ggg..",
                "..VgV..",
                ".......",
                ".......",
                "-.....-"),
            L(14, 25,
                ".........",
                ".cc.v.cc.",
                ".cc.v.cc.",
                "....v....",
                ".gg...gg.",
                ".gg...gg.",
                "........."),
            L(15, 27,
                "........",
                "........",
                "........",
                "-......-",
                "-......-",
                "........",
                ".dvvvvd.",
                ".dvvvvd."),
            L(16, 25,
                "........",
                "...cc...",
                "...dd...",
                "...dd...",
                "...dd...",
                "...dd...",
                "...cc...",
                "........"),
            L(17, 25,
                "--....--",
                "-......-",
                "..VggV..",
                "..gggg..",
                "..gggg..",
                "..VggV..",
                "-......-",
                "--....--"),
            L(18, 28,
                ".........",
                ".........",
                "....c....",
                "...cdc...",
                "..cdddc..",
                ".cdddddc.",
                ".........",
                "........."),
            L(19, 29,
                ".......",
                ".v.v.v.",
                ".......",
                "ccccccc",
                ".......",
                ".......",
                "ggggggg",
                "ggggggg",
                "......."),
            L(20, 18,
                "........",
                ".*....*.",
                "........",
                "..dddd..",
                "..dddd..",
                "........",
                ".F....F.",
                "........"),
            // ---- 21 a 30: colmeia (fica no tabuleiro e solta uma abelha por golpe)
            L(21, 23,
                ".......",
                ".......",
                ".......",
                ".......",
                ".......",
                ".......",
                "..h.h..").Bees(8),
            L(22, 21,
                "........",
                "........",
                "..cccc..",
                "........",
                "........",
                "........",
                "........",
                "h..hh..h").Bees(10),
            L(23, 23,
                "-.....-",
                ".......",
                ".ggggg.",
                ".ggggg.",
                ".......",
                ".......",
                "-h.h.h-").Bees(10),
            L(24, 23,
                "........",
                ".v....v.",
                "........",
                "...hh...",
                "...--...",
                "........",
                ".v....v.",
                "........").Bees(12),
            L(25, 21,
                ".........",
                ".........",
                "..v.v.v..",
                ".........",
                "ccccccccc",
                "ggggggggg",
                "ggggggggg"),
            L(26, 23,
                "---..---",
                "--....--",
                "-......-",
                "........",
                "........",
                "-.cddc.-",
                "--h..h--",
                "---..---").Bees(14),
            L(27, 25,
                ".......",
                ".d...d.",
                ".......",
                "..ggg..",
                "..ggg..",
                ".......",
                "h..h..h").Bees(15),
            L(28, 23,
                "........",
                ".vc..cv.",
                ".c....c.",
                "...vv...",
                "...vv...",
                ".c....c.",
                ".vc..cv.",
                "........"),
            L(29, 23,
                "........",
                "........",
                "dd....dd",
                "gg....gg",
                "gg....gg",
                "dd....dd",
                "........",
                ".h.hh.h.").Bees(15),
            L(30, 21,
                ".........",
                "....F....",
                ".........",
                ".v.v.v.v.",
                ".........",
                "ccccccccc",
                ".........",
                "h.h.h.h.h").Bees(15),
            // ---- 31 a 40: folhagem (cobertura de um golpe: esconde o que a fase pede)
            L(31, 21,
                ".......",
                ".......",
                "..c.c..",
                ".c.c.c.",
                "..c.c..",
                ".......",
                ".......")
                .Cover(
                    ".......",
                    ".......",
                    ".fffff.",
                    ".fffff.",
                    ".fffff.",
                    ".......",
                    "......."),
            L(32, 19,
                "........",
                "c......c",
                "c......c",
                "...vv...",
                "...vv...",
                "c......c",
                "c......c",
                "........")
                .Cover(
                    "........",
                    "ff....ff",
                    "ff....ff",
                    "........",
                    "........",
                    "ff....ff",
                    "ff....ff",
                    "........"),
            L(33, 23,
                "-......-",
                "..vvvv..",
                "........",
                "...gg...",
                "...gg...",
                "........",
                "..vvvv..",
                "-......-")
                .Cover(
                    "-......-",
                    "..ffff..",
                    ".f....f.",
                    ".f....f.",
                    ".f....f.",
                    ".f....f.",
                    "..ffff..",
                    "-......-"),
            L(34, 23,
                ".......",
                ".v...v.",
                ".......",
                "...v...",
                ".......",
                ".c.c.c.",
                ".h...h.").Bees(10)
                .Cover(
                    ".......",
                    "fffffff",
                    ".......",
                    "..fff..",
                    ".......",
                    "fffffff",
                    "......."),
            L(35, 23,
                "........",
                "........",
                "..cccc..",
                "..cvvc..",
                "..cvvc..",
                "..cccc..",
                "........",
                "........")
                .Cover(
                    "........",
                    "........",
                    "..ffff..",
                    "..ffff..",
                    "..ffff..",
                    "..ffff..",
                    "........",
                    "........"),
            L(36, 23,
                "--.....--",
                "-.......-",
                "..ggggg..",
                "..gVgVg..",
                "..ggggg..",
                "-.......-",
                "--.....--")
                .Cover(
                    "--.....--",
                    "-.......-",
                    "..fffff..",
                    "..fffff..",
                    "..fffff..",
                    "-.......-",
                    "--.....--"),
            L(37, 23,
                "........",
                ".d....d.",
                "........",
                "...cc...",
                "...cc...",
                "........",
                "h.h..h.h").Bees(12)
                .Cover(
                    "........",
                    "ff....ff",
                    "ff....ff",
                    "..ffff..",
                    "..ffff..",
                    "........",
                    "........"),
            L(38, 19,
                ".......",
                ".v.v.v.",
                ".......",
                ".c.c.c.",
                ".......",
                ".v.v.v.",
                ".......")
                .Cover(
                    ".......",
                    "fffffff",
                    ".......",
                    "fffffff",
                    ".......",
                    "fffffff",
                    "......."),
            L(39, 19,
                ".........",
                ".........",
                "..ccccc..",
                "..cvvvc..",
                "..ccccc..",
                ".........",
                ".........",
                ".........").Hard()
                .Cover(
                    ".........",
                    ".........",
                    ".fffffff.",
                    ".fffffff.",
                    ".fffffff.",
                    ".........",
                    ".........",
                    "........."),
            L(40, 21,
                "....M....",
                ".........",
                ".v.....v.",
                ".........",
                "..c.c.c..",
                ".........",
                "h...h...h").Bees(10)
                .Cover(
                    ".........",
                    ".........",
                    "fff...fff",
                    "fff...fff",
                    "..fffff..",
                    ".........",
                    "........."),
            // ---- 41 a 50: caixote colorido (só quebra com combinação da cor dele, ou com power-up)
            L(41, 21,
                ".......",
                ".......",
                ".RR.YY.",
                ".RR.YY.",
                ".......",
                ".......",
                "......."),
            L(42, 21,
                "........",
                ".G....P.",
                ".G....P.",
                "...RR...",
                "...YY...",
                ".P....G.",
                ".P....G.",
                "........"),
            L(43, 21,
                "........",
                "........",
                "RRccccYY",
                "........",
                "........",
                "GGccccPP",
                "........"),
            L(44, 23,
                "-.....-",
                ".ggggg.",
                ".gRgYg.",
                ".ggggg.",
                ".gGgPg.",
                ".ggggg.",
                "-.....-"),
            L(45, 19,
                "........",
                ".RYGPRY.",
                "........",
                ".v....v.",
                "........",
                ".GPRYGP.",
                "cccccccc",
                "........").Hard(),
            L(46, 21,
                ".......",
                ".R...Y.",
                ".......",
                ".......",
                ".......",
                ".G...P.",
                "h..h..h").Bees(12)
                .Cover(
                    ".......",
                    "fff.fff",
                    ".......",
                    ".......",
                    ".......",
                    "fff.fff",
                    "......."),
            L(47, 23,
                "........",
                "........",
                "..RRYY..",
                "..RRYY..",
                "..GGPP..",
                "..GGPP..",
                "........",
                "........"),
            L(48, 19,
                ".........",
                ".v.R.Y.v.",
                ".........",
                ".G.v.v.P.",
                ".........",
                ".v.Y.R.v.",
                "........."),
            L(49, 19,
                ".........",
                ".RR.c.YY.",
                ".RR.c.YY.",
                "ggggggggg",
                ".GG.c.PP.",
                ".........",
                ".........").Hard(),
            L(50, 23,
                "...*.*...",
                ".........",
                ".R.Y.G.P.",
                ".........",
                ".........",
                ".ccccccc.",
                ".........",
                "h...h...h").Bees(9)
                .Cover(
                    ".........",
                    ".........",
                    "fffffffff",
                    ".........",
                    ".........",
                    "fffffffff",
                    ".........",
                    "........."),
            // ---- 51 a 55: arbusto 2x2 (5 golpes)
            L(51, 21,
                "........",
                "........",
                "........",
                "...BB...",
                "...BB...",
                "........",
                "........",
                "........"),
            L(52, 19,
                "........",
                ".BB..BB.",
                ".BB..BB.",
                "........",
                "........",
                "...cc...",
                "...cc...",
                "........"),
            L(53, 21,
                "........",
                "BB....BB",
                "BB....BB",
                "........",
                "...BB...",
                "...BB...",
                "........")
                .Cover(
                    "........",
                    "........",
                    "........",
                    "..ffff..",
                    "..ffff..",
                    "..ffff..",
                    "........"),
            L(54, 21,
                "........",
                ".v.BB.v.",
                "...BB...",
                "........",
                ".RR..YY.",
                "........",
                "h..hh..h").Bees(12),
            L(55, 19,
                ".........",
                ".BB.d.BB.",
                ".BB.d.BB.",
                ".........",
                ".........",
                ".BB.d.BB.",
                ".BB.d.BB.",
                ".........").Hard()
                .Cover(
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".fffffff.",
                    ".fffffff.",
                    "........."),
            // ---- 56 a 60: portal (a peça entra num lado e sai no outro)
            L(56, 19,
                ".......",
                ".......",
                "1.....2",
                "-ddddd-",
                "x.....w",
                ".......",
                "......."),
            L(57, 19,
                "........",
                "........",
                "12....34",
                "--gggg--",
                "yzggggwx",
                "..gggg..",
                "........"),
            L(58, 19,
                ".......",
                ".R.Y.G.",
                ".......",
                "1.....2",
                "-ccccc-",
                "x.....w",
                ".......",
                "h..h..h").Bees(12),
            L(59, 19,
                ".........",
                ".BB...BB.",
                ".BB...BB.",
                "12.RYG.34",
                "--ddddd--",
                "yz.....wx",
                ".vv...vv.",
                ".........").Super(),
            L(60, 19,
                "....F....",
                ".........",
                ".BB.*.BB.",
                ".BB...BB.",
                ".........",
                ".v.v.v.v.",
                ".........",
                ".........")
                .Cover(
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".fffffff.",
                    ".........",
                    "........."),
            // ---- 61 a 70: runa (só power-up quebra)
            L(61, 21,
                ".......",
                ".......",
                "..*.*..",
                ".r.r.r.",
                "..*.*..",
                ".......",
                "......."),
            L(62, 21,
                "........",
                "........",
                ".r....r.",
                "........",
                "..cccc..",
                "........",
                ".r....r.",
                "........"),
            L(63, 23,
                "-.....-",
                ".......",
                ".grgrg.",
                ".ggggg.",
                ".grgrg.",
                ".......",
                "-.....-"),
            L(64, 23,
                ".......",
                "..r.r..",
                ".......",
                ".c.c.c.",
                ".......",
                "..r.r..",
                "h..h..h").Bees(10)
                .Cover(
                    ".......",
                    ".......",
                    ".......",
                    ".fffff.",
                    ".......",
                    ".......",
                    "......."),
            L(65, 19,
                ".........",
                ".r.vvv.r.",
                ".........",
                ".RR...YY.",
                ".........",
                ".r.vvv.r.",
                ".........").Hard(),
            L(66, 17,
                "........",
                "........",
                "........",
                ">rrrrrr.",
                "........",
                ".v.vv.v.",
                "........"),
            L(67, 21,
                ".......",
                ".......",
                "1.r.r.2",
                "-ccccc-",
                "x.....w",
                ".r...r.",
                "......."),
            L(68, 21,
                "........",
                ".BB..BB.",
                ".BB..BB.",
                "........",
                "r......r",
                "........",
                "...rr...",
                "........"),
            L(69, 19,
                ".........",
                ".r.d.d.r.",
                ".........",
                "..v.v.v..",
                ".........",
                ".r.d.d.r.",
                ".........",
                ".........").Super()
                .Cover(
                    ".........",
                    ".........",
                    ".........",
                    "fffffffff",
                    ".........",
                    ".........",
                    ".........",
                    "........."),
            L(70, 19,
                "....M....",
                ".........",
                ".r.r.r.r.",
                ".........",
                ".ccccccc.",
                ".........",
                ".*.....*.",
                "........."),
            // ---- 71 a 80: slime (cobertura em massa: toma uma faixa do tabuleiro e esconde o que a fase pede)
            L(71, 21,
                ".......",
                ".......",
                "..v.v..",
                ".......",
                "..v.v..",
                ".......",
                ".......")
                .Cover(
                    ".......",
                    ".......",
                    ".sssss.",
                    ".sssss.",
                    ".sssss.",
                    ".......",
                    "......."),
            L(72, 19,
                "........",
                "........",
                "........",
                "........",
                ".c.cc.c.",
                "c.c..c.c",
                ".c.cc.c.")
                .Cover(
                    "........",
                    "........",
                    "........",
                    "........",
                    "ssssssss",
                    "ssssssss",
                    "ssssssss"),
            L(73, 23,
                ".........",
                ".v.v.v.v.",
                ".........",
                ".........",
                ".........",
                ".........",
                ".........")
                .Cover(
                    "sssssssss",
                    "sssssssss",
                    "sssssssss",
                    ".........",
                    ".........",
                    ".........",
                    "........."),
            L(74, 23,
                ".......",
                ".......",
                ".R.Y.G.",
                "..P.R..",
                ".......",
                ".......",
                "h.h.h.h").Bees(12)
                .Cover(
                    ".......",
                    ".......",
                    "sssssss",
                    "sssssss",
                    ".......",
                    ".......",
                    "......."),
            L(75, 20,
                ".........",
                ".r.....r.",
                "..v.v.v..",
                ".........",
                "..v.v.v..",
                ".........",
                ".........").Hard()
                .Cover(
                    ".........",
                    ".........",
                    ".sssssss.",
                    ".sssssss.",
                    ".sssssss.",
                    ".........",
                    "........."),
            L(76, 19,
                "........",
                ".RR..YY.",
                ".RR..YY.",
                "........",
                "........",
                ".c.cc.c.",
                "........")
                .Cover(
                    "........",
                    "........",
                    "........",
                    "........",
                    "ssssssss",
                    "ssssssss",
                    "ssssssss"),
            L(77, 17,
                ".......",
                ".......",
                "1.....2",
                "-.v.v.-",
                "x.....w",
                "..v.v..",
                ".......")
                .Cover(
                    ".......",
                    ".......",
                    ".......",
                    ".sssss.",
                    ".sssss.",
                    ".sssss.",
                    "......."),
            L(78, 19,
                "........",
                "..BBBB..",
                "..BBBB..",
                "........",
                "........",
                ".v.vv.v.",
                "........")
                .Cover(
                    "........",
                    "ssssssss",
                    "ssssssss",
                    "........",
                    "........",
                    "ffffffff",
                    "........"),
            L(79, 18,
                ".........",
                ".vv.r.vv.",
                "....d....",
                "....d....",
                ".RR.d.YY.",
                "....r....",
                ".........",
                ".........").Super()
                .Cover(
                    ".........",
                    "sss...sss",
                    "sss...sss",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    "........."),
            L(80, 21,
                ".........",
                "...F.F...",
                ".........",
                "..v.v.v..",
                ".........",
                "..c.c.c..",
                ".........",
                "h...h...h").Bees(10)
                .Cover(
                    ".........",
                    ".........",
                    ".........",
                    ".sssssss.",
                    ".sssssss.",
                    ".sssssss.",
                    ".........",
                    "........."),
            // ---- 81 a 90: armário de poções 2x2 (três pares, cada um sai com combinação da cor)
            L(81, 21,
                "........",
                "........",
                "........",
                "...55...",
                "...55...",
                "........",
                "........",
                "........"),
            L(82, 21,
                "........",
                ".55..66.",
                ".55..66.",
                "........",
                "........",
                ".77..88.",
                ".77..88.",
                "........"),
            L(83, 19,
                ".........",
                ".55...66.",
                ".55...66.",
                ".........",
                "ccccccccc",
                ".........",
                "........."),
            L(84, 17,
                "........",
                "...77...",
                "...77...",
                "........",
                ".c....c.",
                "........",
                "h..hh..h").Bees(10)
                .Cover(
                    "........",
                    "........",
                    "........",
                    "........",
                    ".ff..ff.",
                    "........",
                    "........"),
            L(85, 20,
                ".........",
                ".55.r.66.",
                ".55...66.",
                "...vvv...",
                ".77...88.",
                ".77.r.88.",
                ".........").Hard(),
            L(86, 15,
                "........",
                "........",
                "...55...",
                "...55...",
                "........",
                ".v....v.",
                "........")
                .Cover(
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "ssssssss",
                    "ssssssss"),
            L(87, 17,
                "........",
                ".55..66.",
                ".55..66.",
                "1......2",
                "-gggggg-",
                "x......w",
                "........"),
            L(88, 19,
                "..........",
                ".BB.55.BB.",
                ".BB.55.BB.",
                "..........",
                "..........",
                ".RR....YY.",
                "..........",
                ".........."),
            L(89, 17,
                ".........",
                ".55.c.66.",
                ".55.c.66.",
                ".........",
                ".77.c.88.",
                ".77.c.88.",
                ".........",
                ".........").Super()
                .Cover(
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".ff...ff.",
                    ".ff...ff.",
                    ".........",
                    "........."),
            L(90, 21,
                "....M....",
                ".........",
                ".55...66.",
                ".55.*.66.",
                ".........",
                ".c.c.c.c.",
                ".........",
                ".........")
                .Cover(
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    "sssssssss",
                    "sssssssss",
                    "sssssssss"),
            // ---- 91 a 100: bambu (sempre a linha inteira; cada golpe puxa uma casa para dentro da máquina)
            L(91, 19,
                ".......",
                ".......",
                ".......",
                ".......",
                "bbbbbbb",
                ".......",
                ".......",
                "......."),
            L(92, 19,
                "........",
                "..c..c..",
                "........",
                "........",
                "bbbbbbbb",
                "........",
                "........",
                "........"),
            L(93, 23,
                "........",
                "........",
                "........",
                "bbbbbbbb",
                "gggggggg",
                "gggggggg",
                "gggggggg"),
            L(94, 19,
                ".......",
                ".v.v.v.",
                ".......",
                ".......",
                "bbbbbbb",
                ".......",
                ".......",
                "h..h..h").Bees(12),
            L(95, 18,
                ".........",
                ".55...66.",
                ".55.r.66.",
                ".........",
                "bbbbbbbbb",
                ".........",
                ".v.v.v.v.",
                ".........").Hard(),
            L(96, 17,
                "........",
                "........",
                "........",
                "bbbbbbbb",
                "........",
                ".c.cc.c.",
                "........")
                .Cover(
                    "........",
                    "........",
                    "........",
                    "........",
                    "ssssssss",
                    "ssssssss",
                    "ssssssss"),
            L(97, 17,
                ".......",
                ".R.Y.G.",
                "1.....2",
                "-ccccc-",
                "x.....w",
                ".......",
                "bbbbbbb",
                "......."),
            L(98, 19,
                "........",
                ".BB..BB.",
                ".BB..BB.",
                "........",
                "bbbbbbbb",
                "........",
                ".v.vv.v.",
                "........")
                .Cover(
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "ffffffff",
                    "........"),
            L(99, 20,
                ".........",
                ".55.r.66.",
                ".55.r.66.",
                ".........",
                "bbbbbbbbb",
                ".........",
                ".v..v..v.",
                ".........").Super()
                .Cover(
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    "sssssssss",
                    "........."),
            L(100, 21,
                "..F.M.F..",
                ".........",
                ".BB.r.BB.",
                ".BB.r.BB.",
                ".........",
                "bbbbbbbbb",
                ".........",
                "h...h...h").Bees(9),
        };

        [MenuItem("Royal Aves/Campanha/Reescrever fases novas (copia as antigas em Backups)")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Gere as fases fora do Play Mode.");
            foreach (var recipe in Recipes) Validate(recipe);
            var folder = "Backups/campanha-antiga-" + DateTime.Now.ToString("yyyy-MM-dd");
            Directory.CreateDirectory(folder);
            foreach (var recipe in Recipes)
            {
                Backup(LevelsFolder + "Level_" + recipe.level + ".asset", folder);
                Backup(TargetsFolder + "TargetLevel" + recipe.level + ".asset", folder);
            }
            var report = new List<string>();
            foreach (var recipe in Recipes) report.Add(Build(recipe));
            AssetDatabase.SaveAssets();
            LevelStudioWindow.CampaignChanged(Recipes.Select(recipe => recipe.level));
            Debug.Log("[Campanha] " + Recipes.Length + " fases gravadas. Antigas em " + folder + ".\n" + string.Join("\n", report));
        }

        /// Regrava só as fases pedidas (as outras ficam como estão, com os ajustes feitos à mão).
        public static void BuildOnly(params int[] levels)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Gere as fases fora do Play Mode.");
            var chosen = Recipes.Where(recipe => levels.Contains(recipe.level)).ToArray();
            foreach (var recipe in chosen) Validate(recipe);
            var report = chosen.Select(Build).ToList();
            AssetDatabase.SaveAssets();
            LevelStudioWindow.CampaignChanged(levels);
            Debug.Log("[Campanha] " + chosen.Length + " fases regravadas.\n" + string.Join("\n", report));
        }

        // só a primeira cópia do dia vale: rodar de novo não troca o backup pela fase já reescrita
        static void Backup(string file, string folder)
        {
            var copy = folder + "/" + Path.GetFileName(file);
            if (File.Exists(file) && !File.Exists(copy)) File.Copy(file, copy);
        }

        const string Known = ".-gcdCDvV>^*FMhfRYGPB1234wxyzrs5678b";
        const string Entries = "1234", Exits = "wxyz", Crates = "RYGP", Shelves = "5678";
        // índice da cor (vermelho, amarelo, verde, azul, roxo) de cada letra de caixote e de armário
        static readonly int[] KindOf = { 0, 1, 2, 4 };

        static void Validate(Recipe recipe)
        {
            if (recipe.rows == null || recipe.rows.Length < 3) throw new InvalidOperationException("Fase " + recipe.level + ": mapa vazio.");
            var cols = recipe.rows[0].Length;
            foreach (var row in recipe.rows)
            {
                if (row.Length != cols) throw new InvalidOperationException("Fase " + recipe.level + ": linhas de tamanhos diferentes.");
                foreach (var letter in row)
                    if (Known.IndexOf(letter) < 0) throw new InvalidOperationException("Fase " + recipe.level + ": letra desconhecida '" + letter + "'.");
            }
            if (cols < 3 || cols > 12 || recipe.rows.Length > 12) throw new InvalidOperationException("Fase " + recipe.level + ": tamanho fora do limite.");
            var map = string.Concat(recipe.rows);
            if (recipe.cover != null && (recipe.cover.Length != recipe.rows.Length || recipe.cover.Any(row => row.Length != cols)))
                throw new InvalidOperationException("Fase " + recipe.level + ": o mapa de coberturas tem outro tamanho.");
            for (var r = 0; r < recipe.rows.Length; r++)
            {
                var row = recipe.rows[r];
                if (row.IndexOf('b') >= 0 && (r == 0 || row.Any(l => l != 'b'))) throw new InvalidOperationException("Fase " + recipe.level + ": o bambu ocupa a linha inteira (e não a de entrada).");
                for (var c = 0; c < cols; c++)
                    if (row[c] == '-' && "fs".IndexOf(recipe.CoverAt(c, r)) >= 0) throw new InvalidOperationException("Fase " + recipe.level + ": cobertura em cima de buraco.");
            }
            // a linha de cima é por onde as peças entram: nada que tome a casa pode ficar nela
            foreach (var letter in recipe.rows[0])
                if (".-gf>^*FM".IndexOf(letter) < 0) throw new InvalidOperationException("Fase " + recipe.level + ": bloqueador na linha de entrada.");
            if ((map.IndexOf('h') >= 0) != (recipe.bees > 0)) throw new InvalidOperationException("Fase " + recipe.level + ": colmeia e número de abelhas não combinam.");
            for (var i = 0; i < Entries.Length; i++)
            {
                int ins = map.Count(l => l == Entries[i]), outs = map.Count(l => l == Exits[i]);
                if (ins != outs || ins > 1) throw new InvalidOperationException("Fase " + recipe.level + ": portal " + Entries[i] + " sem par.");
            }
            Func<int, int, char> at = (c, r) => c < 0 || r < 0 || r >= recipe.rows.Length || c >= cols ? '-' : recipe.rows[r][c];
            for (var r = 0; r < recipe.rows.Length; r++)
                for (var c = 0; c < cols; c++)
                {
                    var letter = at(c, r);
                    if (letter != 'B' && Shelves.IndexOf(letter) < 0) continue;
                    // blocos 2x2: a casa precisa ter vizinha igual de um lado e em cima ou embaixo
                    var side = at(c - 1, r) == letter || at(c + 1, r) == letter;
                    var up = at(c, r - 1) == letter || at(c, r + 1) == letter;
                    if (!side || !up) throw new InvalidOperationException("Fase " + recipe.level + ": bloco 2x2 incompleto em " + c + "," + r + ".");
                }
        }

        static string Build(Recipe recipe)
        {
            var number = recipe.level;
            var source = LoadingManager.LoadlLevel(number, "Levels/Level_");
            if (source == null) throw new InvalidOperationException("Fase " + number + " não existe na campanha.");
            // da fase antiga ficam só as configurações de fundo e de pontuação; o tabuleiro começa em branco
            var data = Playground.Clone(source);
            data.fields = data.fields.Take(1).ToList();
            data.currentSublevelIndex = data.selectedTutorial = 0;
            data.levelNum = number;
            data.limitType = LIMIT.MOVES;
            var five = FiveColors.Contains(number);
            data.limit = recipe.moves + (five ? FiveColorsExtraMoves : 0);
            data.colorLimit = five ? 5 : recipe.colors;
            data.pieceColors?.Clear();
            data.difficulty = recipe.difficulty;
            var field = data.fields[0];
            field.frankingMachines.Clear();
            field.noRegenLevel = field.scrollLevel = field.switchSublevelNoMatch = false;
            int rows = recipe.rows.Length, cols = recipe.rows[0].Length;
            PlaygroundWindow.Resize(field, cols, rows, true);

            var crateLayers = SquareUtils.GetLayersCount(SquareTypes.SolidBlock);
            void Blocker(int c, int r, SquareTypes type, int times = 1)
            {
                for (var i = 0; i < times; i++)
                {
                    var error = PlaygroundWindow.Paint(field, c, r, PlaygroundWindow.Kind.Bloqueador, type, ItemsTypes.NONE, 0);
                    if (error != null) throw new InvalidOperationException("Fase " + number + " (" + c + "," + r + "): " + error);
                }
            }
            void PowerUp(int c, int r, ItemsTypes type)
            {
                var error = PlaygroundWindow.Paint(field, c, r, PlaygroundWindow.Kind.PowerUp, SquareTypes.EmptySquare, type, 0);
                if (error != null) throw new InvalidOperationException("Fase " + number + " (" + c + "," + r + "): " + error);
            }

            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                {
                    var letter = recipe.rows[r][c];
                    if (letter == '-') { PlaygroundWindow.Paint(field, c, r, PlaygroundWindow.Kind.Buraco, SquareTypes.NONE, ItemsTypes.NONE, 0); continue; }
                    // a grama vai primeiro: o que vier depois fica por cima dela (um clique já põe as duas camadas)
                    if (letter == 'g' || letter == 'C' || letter == 'D' || letter == 'V') Blocker(c, r, SquareTypes.SugarSquare);
                    switch (letter)
                    {
                        case 'c': case 'C': Blocker(c, r, SquareTypes.SolidBlock); break;
                        case 'd': case 'D':
                            if (crateLayers < 2) throw new InvalidOperationException("A caixa não tem segunda camada.");
                            Blocker(c, r, SquareTypes.SolidBlock, 2);
                            break;
                        case 'v': case 'V': Blocker(c, r, VaseLayer.BlockType); break;
                        case 'h': Blocker(c, r, HiveLayer.BlockType); break;
                        case 'f': Blocker(c, r, FoliageLayer.BlockType); break;
                        case 'B': Blocker(c, r, BushLayer.BlockType); break;
                        case 'r': Blocker(c, r, RuneLayer.BlockType); break;
                        case 's': Blocker(c, r, (SquareTypes)23); break;
                        case 'b': Blocker(c, r, BambooLayer.BlockType); break;
                        case 'R': case 'Y': case 'G': case 'P': Blocker(c, r, ColorCrateLayer.TypeOf(KindOf[Crates.IndexOf(letter)])); break;
                        case '5': case '6': case '7': case '8': Blocker(c, r, PotionShelfLayer.TypeOf(KindOf[Shelves.IndexOf(letter)])); break;
                        case '>': PowerUp(c, r, ItemsTypes.HORIZONTAL_STRIPED); break;
                        case '^': PowerUp(c, r, ItemsTypes.VERTICAL_STRIPED); break;
                        case '*': PowerUp(c, r, ItemsTypes.PACKAGE); break;
                        case 'F': PowerUp(c, r, ItemsTypes.MARMALADE); break;
                        case 'M': PowerUp(c, r, ItemsTypes.MULTICOLOR); break;
                    }
                    // a cobertura entra por último: fica por cima de tudo na casa e é quem leva o primeiro golpe
                    var over = recipe.CoverAt(c, r);
                    if (over == 'f') Blocker(c, r, FoliageLayer.BlockType);
                    if (over == 's') Blocker(c, r, (SquareTypes)23);
                }

            // Entradas de peça: a de cima de cada coluna e a que fica logo abaixo de um buraco (a peça não atravessa
            // buraco). É a mesma regra que o Editor de fases aplica.
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                {
                    var cell = PlaygroundWindow.At(field, c, r);
                    cell.position = new Vector2Int(c, r);
                    cell.direction = Vector2.down;
                    var hole = PlaygroundWindow.IsHole(cell);
                    cell.enterSquare = !hole && (r == 0 || PlaygroundWindow.IsHole(PlaygroundWindow.At(field, c, r - 1)));
                }
            // Portais: a peça que chega na entrada sai na casa de saída, que por isso não cria peça sozinha.
            for (var i = 0; i < Entries.Length; i++)
            {
                SquareBlocks from = null, to = null;
                for (var r = 0; r < rows; r++)
                    for (var c = 0; c < cols; c++)
                    {
                        if (recipe.rows[r][c] == Entries[i]) from = PlaygroundWindow.At(field, c, r);
                        if (recipe.rows[r][c] == Exits[i]) to = PlaygroundWindow.At(field, c, r);
                    }
                if (from == null || to == null) continue;
                from.isEnterTeleport = true;
                from.teleportCoordinatesLinked = to.position;
                to.teleportCoordinatesLinkedBack = from.position;
                to.enterSquare = false;
            }
            field.layers = Mathf.Max(1, field.levelSquares.Where(c => c != null).Select(c => c.blocks.Count).DefaultIfEmpty(1).Max());

            // Objetivos: tudo o que a fase tem para limpar.
            var map = string.Concat(recipe.rows);
            var goals = new List<string>();
            if (map.IndexOfAny(new[] { 'c', 'd', 'C', 'D' }) >= 0) goals.Add("SolidBlock");
            if (map.IndexOfAny(new[] { 'v', 'V' }) >= 0) goals.Add(BlockerGoals.Vases);
            if (map.IndexOf('h') >= 0) goals.Add(BlockerGoals.Bees);
            if (map.IndexOf('B') >= 0) goals.Add(BlockerGoals.Bushes);
            if (map.IndexOfAny(Crates.ToCharArray()) >= 0) goals.Add(BlockerGoals.ColorCrates);
            if (map.IndexOfAny(Shelves.ToCharArray()) >= 0) goals.Add(BlockerGoals.Potions);
            if (map.IndexOf('b') >= 0) goals.Add(BlockerGoals.Bamboo);
            if (map.IndexOf('r') >= 0) goals.Add(BlockerGoals.Runes);
            // o arbusto planta grama ao quebrar: a grama dele é meta também
            if (map.IndexOfAny(new[] { 'g', 'C', 'D', 'V', 'B' }) >= 0) goals.Add("SugarSquare");
            // o slime esconde o objetivo e só é objetivo quando a fase não tem mais nada para limpar; a folhagem é sempre
            // objetivo (a fase não termina com folhagem no tabuleiro)
            var covers = map + (recipe.cover == null ? "" : string.Concat(recipe.cover));
            if (goals.Count == 0 && covers.IndexOf('s') >= 0) goals.Add("Moss");
            if (covers.IndexOf('f') >= 0) goals.Add("Foliage");
            // o painel de objetivos mostra até quatro; sem espaço, o arbusto fica só com a meta de grama (ela só nasce quando
            // ele quebra, então quebrar o arbusto continua obrigatório)
            if (goals.Count > 4 && goals.Contains(BlockerGoals.Bushes) && goals.Contains("SugarSquare")) goals.Remove(BlockerGoals.Bushes);
            if (goals.Count > 4) throw new InvalidOperationException("Fase " + number + " com mais de quatro objetivos.");
            if (goals.Count == 0) throw new InvalidOperationException("Fase " + number + " sem objetivo.");

            var config = Resources.Load<TargetEditorScriptable>("Levels/TargetEditorScriptable");
            var path = TargetsFolder + "TargetLevel" + number + ".asset";
            var targets = AssetDatabase.LoadAssetAtPath<TargetLevel>(path);
            if (targets == null)
            {
                targets = ScriptableObject.CreateInstance<TargetLevel>();
                AssetDatabase.CreateAsset(targets, path);
            }
            if (targets.targets == null) targets.targets = new TargetList();
            targets.targets.Clear();
            var primary = -1;
            foreach (var goal in goals)
            {
                var type = config.targets.FindIndex(t => t.name == goal);
                if (type < 0) throw new InvalidOperationException("Objetivo não registrado: " + goal);
                if (primary < 0) primary = type;
                targets.AddTargetType(type, config);
                var amount = goal == BlockerGoals.Bees ? recipe.bees : BlockerGoals.CountsFromBoard(goal) ? BlockerGoals.Count(data, goal) : -1;
                if (amount < 0) continue;
                foreach (var entry in targets.targets.Where(t => t.targetType.type == type))
                    entry.CountDrawer.count = amount;
            }
            EditorUtility.SetDirty(targets);

            data.LoadTargetObject();
            data.SetTarget(primary);
            ScriptableLevelManager.SaveLevel(LevelsFolder, number, data);
            return "Fase " + number + ": " + cols + "x" + rows + ", " + data.limit + " jogadas, " + data.colorLimit + " cores, objetivos: " + string.Join(" + ", goals);
        }
    }
}
