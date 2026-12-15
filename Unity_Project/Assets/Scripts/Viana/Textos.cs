// ============================================================================
// Textos.cs
// A TABELA de textos da interface em português e inglês.
// Cada texto tem uma "chave" (ex.: "menu.livre") e duas traduções: [0] = PT, [1] = EN.
// Para acrescentar um texto novo, junta uma linha à tabela.
//
// Uso: Textos.Obter("menu.livre") devolve o texto no idioma das Definicoes.
// ============================================================================

using System.Collections.Generic;

namespace Viana
{
    public static class Textos
    {
        // Dicionário: chave -> { português, inglês }.
        static readonly Dictionary<string, string[]> tabela = new Dictionary<string, string[]>
        {
            // ----- Menu inicial (E01) -----
            { "menu.titulo",       new[] { "Viana S+T+ARTS Center", "Viana S+T+ARTS Center" } },
            { "menu.subtitulo",    new[] { "Visita virtual 3D", "3D virtual tour" } },
            { "menu.livre",        new[] { "Exploração Livre", "Free Exploration" } },
            { "menu.setas",        new[] { "Navegação por Setas", "Arrow Navigation" } },
            { "menu.guiada",       new[] { "Visita Guiada", "Guided Tour" } },
            { "menu.embreve",      new[] { "Em breve", "Coming soon" } },
            { "menu.definicoes",   new[] { "Definições", "Settings" } },
            { "menu.sair",         new[] { "Sair", "Quit" } },

            // ----- Definições (E10) -----
            { "def.titulo",        new[] { "Definições", "Settings" } },
            { "def.idioma",        new[] { "Idioma", "Language" } },
            { "def.qualidade",     new[] { "Qualidade gráfica", "Graphics quality" } },
            { "def.volume",        new[] { "Volume", "Volume" } },
            { "def.sensibilidade", new[] { "Sensibilidade da câmara", "Camera sensitivity" } },
            { "def.fps",           new[] { "Contador de FPS", "FPS counter" } },
            { "def.ligado",        new[] { "Ligado", "On" } },
            { "def.desligado",     new[] { "Desligado", "Off" } },
            { "def.fechar",        new[] { "Fechar", "Close" } },
            { "qualidade.0",       new[] { "Móvel", "Mobile" } },
            { "qualidade.1",       new[] { "Computador", "Desktop" } },

            // ----- Pausa (E11) -----
            { "pausa.titulo",      new[] { "Pausa", "Paused" } },
            { "pausa.retomar",     new[] { "Retomar", "Resume" } },
            { "pausa.continuar",   new[] { "Continuar", "Continue" } },
            { "pausa.definicoes",  new[] { "Definições", "Settings" } },
            { "pausa.menu",        new[] { "Menu inicial", "Main menu" } },
            { "pausa.ajuda",       new[] { "Esc / P – Pausa", "Esc / P – Pause" } },

            // ----- Tutorial de controlos (E02) -----
            { "tutorial.titulo",   new[] { "Como visitar", "How to explore" } },
            { "tutorial.texto",    new[] {
                "W A S D: andar\nRato: olhar à volta\nBotão esquerdo na esfera: abrir um ponto de interesse\nEsc / P: pausa",
                "W A S D: walk\nMouse: look around\nLeft click on a sphere: open a point of interest\nEsc / P: pause" } },
            { "tutorial.continuar", new[] { "Continuar", "Continue" } },

            // ----- Elevador -----
            { "elevador.subir",    new[] { "Subir", "Go up" } },
            { "elevador.descer",   new[] { "Descer", "Go down" } },
            { "elevador.chamar",   new[] { "Chamar o elevador", "Call the lift" } },

            // ----- Controlos de toque (telemóvel) e contador de FPS -----
            { "toque.saltar",      new[] { "Saltar", "Jump" } },
            { "toque.usar",        new[] { "Usar", "Use" } },
            { "fps.texto",         new[] { "FPS {0}  (mín. {1})", "FPS {0}  (min {1})" } },  // {0} = média, {1} = mínimo

            // ----- Lista de pontos de interesse (RF03) -----
            { "lista.titulo",      new[] { "Pontos de interesse", "Points of interest" } },
            { "lista.abrir",       new[] { "Lista (L)", "List (L)" } },
            { "lista.visitado",    new[] { "visitado", "visited" } },
            { "tema.arquitetura",  new[] { "Arquitetura e Património", "Architecture and Heritage" } },
            { "tema.programa",     new[] { "Programa Funcional", "Functional Programme" } },
            { "tema.construtivas", new[] { "Soluções Construtivas", "Construction Solutions" } },
            { "tema.inovacao",     new[] { "Inovação", "Innovation" } },

            // ----- Painel grande do POI -----
            { "poi.fechar",        new[] { "Fechar", "Close" } },
            { "poi.seguinte",      new[] { "Imagem seguinte", "Next image" } },
            { "poi.progresso",     new[] { "POIs visitados: {0} / {1}", "POIs visited: {0} / {1}" } },  // {0} = visitados, {1} = total

            // ----- Visita Guiada (E07) -----
            { "visita.anterior",   new[] { "Anterior", "Previous" } },
            { "visita.seguinte",   new[] { "Seguinte", "Next" } },
            { "visita.pausar",     new[] { "Pausar", "Pause" } },
            { "visita.retomar",    new[] { "Retomar", "Resume" } },
            { "visita.sair",       new[] { "Sair", "Exit" } },
            { "visita.progresso",  new[] { "Paragem {0} de {1}", "Stop {0} of {1}" } },  // {0} = número, {1} = total
            { "visita.concluida",  new[] { "Visita concluída", "Tour complete" } },
            { "visita.recomecar",  new[] { "Recomeçar", "Restart" } },
            { "visita.livre",      new[] { "Exploração Livre", "Free Exploration" } },
            { "visita.entradasul", new[] { "Entrada sul", "South entrance" } },
        };

        // Devolve o texto da chave no idioma atual. Se a chave não existir, mostra-a entre [ ].
        public static string Obter(string chave)
        {
            string[] traducoes;
            if (!tabela.TryGetValue(chave, out traducoes)) return "[" + chave + "]";
            int indice = Definicoes.Idioma == "en" ? 1 : 0;  // 0 = português, 1 = inglês
            return traducoes[indice];
        }
    }
}