using System;
using System.Collections.Generic;
using System.Text;

namespace JogoPong
{
    public class Bola
    {
        public const int Tamanho = 20;
        private const float VelocidadeInicial = 6f;
        private const float VelocidadeMaxima = 14f;

        private readonly Random _aleatorio = new();

        public float X { get; private set; }
        public float Y { get; private set; }
        public float VelocidadeX { get; private set; }
        public float VelocidadeY { get; private set; }

        public Bola(float centroX, float centroY) => Reposicionar(centroX, centroY);

        public Rectangle Limites => new((int)X, (int)Y, Tamanho, Tamanho);

        public void Mover()
        {
            X += VelocidadeX;
            Y += VelocidadeY;
        }

        public void DefinirX(float x) => X = x;
        public void DefinirY(float y) => Y = y;
        public void InverterX() => VelocidadeX = -VelocidadeX;
        public void InverterY() => VelocidadeY = -VelocidadeY;
        public void DefinirVelocidadeY(float v) => VelocidadeY = v;

        public void Acelerar(float fator) =>
            VelocidadeX = Math.Clamp(VelocidadeX * fator, -VelocidadeMaxima, VelocidadeMaxima);

        public void Reposicionar(float centroX, float centroY)
        {
            X = centroX - Tamanho / 2f;
            Y = centroY - Tamanho / 2f;
            VelocidadeX = (_aleatorio.Next(2) == 0 ? -1 : 1) * VelocidadeInicial;
            VelocidadeY = (float)(_aleatorio.NextDouble() * 6 - 3);
            if (Math.Abs(VelocidadeY) < 1f) VelocidadeY = 2f;
        }
    }
}
