using System;
using System.Collections.Generic;
using System.Text;

namespace JogoPong
{
    public class Jogador
    {
        public string Nome { get; }
        public int Pontos { get; private set; }
        public Raquete Raquete { get; }

        public Jogador(string nome, Raquete raquete)
        {
            Nome = nome;
            Raquete = raquete;
        }

        public void Pontuar() => Pontos++;
        public void ZerarPontos() => Pontos = 0;
    }
}
