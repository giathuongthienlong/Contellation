namespace Contellation.Genaral.Structs.QRCoder
{
    internal struct PolynomItem
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PolynomItem"/> struct with the specified coefficient and exponent.
        /// </summary>
        /// <param name="coefficient">The coefficient of the polynomial term. For example, in the term 3x², the coefficient is 3.</param>
        /// <param name="exponent">The exponent of the polynomial term. For example, in the term 3x², the exponent is 2.</param>
        public PolynomItem(int coefficient, int exponent)
        {
            Coefficient = coefficient;
            Exponent = exponent;
        }

        public int Coefficient { get; }

        public int Exponent { get; }
    }
}
