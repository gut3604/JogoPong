using System;
using System.Collections.Generic;
using System.Text;

namespace JogoPong
{
    public class Raquete
    {
        public const int Largura = 15;
        public const int Altura = 100;
        private const int Passo = 8;

        private readonly float _yInicial;

        public float X { get; }
        public float Y { get; private set; }

        public Raquete(float x, float alturaArea)
        {
            X = x;
            _yInicial = (alturaArea - Altura) / 2f;
            Y = _yInicial;
        }

        public Rectangle Limites => new((int)X, (int)Y, Largura, Altura);

        public void Mover(int direcao, float alturaArea) =>
            Y = Math.Clamp(Y + direcao * Passo, 0, alturaArea - Altura); // não ultrapassa os limites

        public void Reposicionar() => Y = _yInicial;
    }
}
