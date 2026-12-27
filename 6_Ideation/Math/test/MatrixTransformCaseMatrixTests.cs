using System;
using Alis.Core.Aspect.Math.Matrix;
using Alis.Core.Aspect.Math.Util;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Core.Aspect.Math.Test
{
    /// <summary>Matrix, quaternion and transformation cases not covered by basic vector arithmetic tests.</summary>
    public class MatrixTransformCaseMatrixTests
    {
        /// <summary>Multiplies pairs of affine Matrix3X2 transforms and checks all six composition entries.</summary>
        [Theory]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 2.125f, -1.75f, 0.875f, 3.875f, 16.75f, -12.5f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, -4.75f, 1.25f, 6.5f, 1.25f, -28.5f, 16.5f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -0.875f, -2.25f, 3.5f, 1.1875f, -2.75f, -20.5f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 1.0f, 0.5f, -0.875f, 1.125f, 105.0f, -48.0f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, -1.5f, 0.5f, -0.25f, -2.0f, -3.0f, 11.0f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 0f, 1.0f, 6.25f, 8.5f, 3.0f, 8.0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -2.75f, 3.0f, 5.375f, -0.75f, 3.75f, 21.0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 7.5f, -1.5f, -5.25f, 3.75f, 42.5f, 12.5f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 1.75f, 3.25f, 0.875f, -4.0f, 21.75f, 3.75f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -1.5f, -0.5f, 1.5f, 2.0f, 92.5f, -46.5f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 2.0f, -1.0f, -3.5f, -0.5f, 8.0f, -3.0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 1.0f, 0f, 5.0f, 9.0f, 34.0f, 42.0f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -0.3125f, -2.5f, 2.8125f, 0.625f, 8.375f, -23.25f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, -4.375f, -0.625f, -0.875f, 2.125f, -42.25f, 8.75f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -2.1875f, -0.9375f, 1.3125f, -1.625f, -14.125f, -19.75f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 0.625f, -0.625f, 0.5f, 1.25f, 106.0f, -53.5f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 0f, 1.25f, -1.75f, -0.75f, 1.5f, 17.5f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, -3.75f, -5.0f, 4.0f, 6.5f, -21.0f, -27.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 0.875f, 0.75f, -0.625f, 1.25f, 144.5f, -153.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 0.75f, 0.75f, 2.75f, -0.25f, -379.0f, 86.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 0.875f, -0.25f, 0.875f, 1.0f, -85.0f, -172.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 0f, 0.5f, -0.5f, 0f, 175.0f, -25.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, -0.5f, -0.5f, 0.5f, -0.5f, -96.0f, 58.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 2.0f, 3.0f, 1.0f, 1.0f, -45.0f, 6.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -1.5f, 0.5f, -0.25f, -2.0f, 15.0f, 11.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 2.0f, -1.0f, -3.5f, -0.5f, 16.0f, 19.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 0f, 1.25f, -1.75f, -0.75f, 16.5f, -8.5f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -0.5f, -0.5f, 0.5f, -0.5f, 98.0f, -44.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 1.0f, 0f, 0f, 1.0f, 0f, 0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, -1.0f, -2.0f, -3.0f, -4.0f, 33.0f, 46.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 2.0f, 3.5f, 5.5f, 6.5f, 16.0f, 6.5f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 5.0f, 2.0f, 8.0f, 5.0f, 7.0f, 19.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 3.5f, 0.25f, 7.0f, -0.75f, 13.0f, -11.25f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -0.5f, 1.5f, -0.5f, 3.5f, 99.5f, -44.5f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, -1.0f, -2.0f, -3.0f, -4.0f, -1.0f, 2.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 7.0f, 10.0f, 15.0f, 22.0f, 28.0f, 40.0f)]
        public void Matrix3X2_Multiply_AffineMatrices_ComputesCompositeTransform(float a11,float a12,float a21,float a22,float a31,float a32,float b11,float b12,float b21,float b22,float b31,float b32,float e11,float e12,float e21,float e22,float e31,float e32)
        {
            Matrix3X2 a=new Matrix3X2(a11,a12,a21,a22,a31,a32);
            Matrix3X2 b=new Matrix3X2(b11,b12,b21,b22,b31,b32);
            Matrix3X2 r=a*b;
            Assert.Equal(e11,r.M11,3);
            Assert.Equal(e12,r.M12,3);
            Assert.Equal(e21,r.M21,3);
            Assert.Equal(e22,r.M22,3);
            Assert.Equal(e31,r.M31,3);
            Assert.Equal(e32,r.M32,3);
        }

        /// <summary>Scales Matrix3X2 entries by positive, negative and zero scalars.</summary>
        [Theory]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -2.0f, -3.0f, 1.0f, -0.5f, -4.0f, -14.0f, 6.0f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -0.5f, -0.75f, 0.25f, -0.125f, -1.0f, -3.5f, 1.5f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 0.5f, 0.75f, -0.25f, 0.125f, 1.0f, 3.5f, -1.5f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 1.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 3.0f, 4.5f, -1.5f, 0.75f, 6.0f, 21.0f, -9.0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, -2.0f, 4.0f, -2.0f, -7.0f, -1.0f, 8.0f, -22.0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, -0.5f, 1.0f, -0.5f, -1.75f, -0.25f, 2.0f, -5.5f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 0.5f, -1.0f, 0.5f, 1.75f, 0.25f, -2.0f, 5.5f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 1.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 3.0f, -6.0f, 3.0f, 10.5f, 1.5f, -12.0f, 33.0f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -2.0f, 0f, 2.5f, -3.5f, -1.5f, -5.0f, 19.0f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -0.5f, 0f, 0.625f, -0.875f, -0.375f, -1.25f, 4.75f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 0.5f, 0f, -0.625f, 0.875f, 0.375f, 1.25f, -4.75f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 1.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 3.0f, 0f, -3.75f, 5.25f, 2.25f, 7.5f, -28.5f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -2.0f, -1.0f, -1.0f, 1.0f, -1.0f, -200.0f, 100.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -0.5f, -0.25f, -0.25f, 0.25f, -0.25f, -50.0f, 25.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 0.5f, 0.25f, 0.25f, -0.25f, 0.25f, 50.0f, -25.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 1.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 3.0f, 1.5f, 1.5f, -1.5f, 1.5f, 300.0f, -150.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, -2.0f, 2.0f, 0f, 0f, 2.0f, -8.0f, -16.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, -0.5f, 0.5f, 0f, 0f, 0.5f, -2.0f, -4.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 0.5f, -0.5f, 0f, 0f, -0.5f, 2.0f, 4.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 1.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 3.0f, -3.0f, 0f, 0f, -3.0f, 12.0f, 24.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, -2.0f, -2.0f, -4.0f, -6.0f, -8.0f, -10.0f, -12.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, -0.5f, -0.5f, -1.0f, -1.5f, -2.0f, -2.5f, -3.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 0.5f, 0.5f, 1.0f, 1.5f, 2.0f, 2.5f, 3.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 1.0f, 1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 3.0f, 3.0f, 6.0f, 9.0f, 12.0f, 15.0f, 18.0f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f, -2.0f, 5.0f, -3.0f, -0.5f, 1.5f, 6.0f, 14.0f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f, -0.5f, 1.25f, -0.75f, -0.125f, 0.375f, 1.5f, 3.5f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f, 0.5f, -1.25f, 0.75f, 0.125f, -0.375f, -1.5f, -3.5f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f, 1.0f, -2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f, 3.0f, -7.5f, 4.5f, 0.75f, -2.25f, -9.0f, -21.0f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f, -2.0f, -6.0f, 0f, 0f, -4.0f, -2.0f, 2.0f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f, -0.5f, -1.5f, 0f, 0f, -1.0f, -0.5f, 0.5f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f, 0.5f, 1.5f, 0f, 0f, 1.0f, 0.5f, -0.5f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f, 1.0f, 3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f, 3.0f, 9.0f, 0f, 0f, 6.0f, 3.0f, -3.0f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f, -2.0f, 0.5f, -1.0f, 1.5f, -2.5f, -20.0f, -40.0f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f, -0.5f, 0.125f, -0.25f, 0.375f, -0.625f, -5.0f, -10.0f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f, 0.5f, -0.125f, 0.25f, -0.375f, 0.625f, 5.0f, 10.0f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f, 1.0f, -0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f, 3.0f, -0.75f, 1.5f, -2.25f, 3.75f, 30.0f, 60.0f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f, -2.0f, -4.0f, 4.0f, -4.0f, 4.0f, 12.0f, -18.0f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f, -0.5f, -1.0f, 1.0f, -1.0f, 1.0f, 3.0f, -4.5f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f, 0.5f, 1.0f, -1.0f, 1.0f, -1.0f, -3.0f, 4.5f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f, 1.0f, 2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f, 3.0f, 6.0f, -6.0f, 6.0f, -6.0f, -18.0f, 27.0f)]
        public void Matrix3X2_ScalarMultiply_ScalesAllEntries(float m11,float m12,float m21,float m22,float m31,float m32,float s,float e11,float e12,float e21,float e22,float e31,float e32)
        {
            Matrix3X2 r=new Matrix3X2(m11,m12,m21,m22,m31,m32)*s;
            Assert.Equal(e11,r.M11,3);
            Assert.Equal(e12,r.M12,3);
            Assert.Equal(e21,r.M21,3);
            Assert.Equal(e22,r.M22,3);
            Assert.Equal(e31,r.M31,3);
            Assert.Equal(e32,r.M32,3);
        }

        /// <summary>Subtracts Matrix3X2 pairs component-wise.</summary>
        [Theory]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 3.5f, -1.5f, -3.25f, 1.5f, 11.0f, -14.0f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 1.5f, 0.75f, -1.5f, 1.25f, 4.5f, 6.5f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 1.0f, -1.0f, 0.75f, 1.5f, -93.0f, 47.0f)]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 2.5f, -0.5f, 0.25f, 3.0f, 3.0f, -11.0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -3.5f, 1.5f, 3.25f, -1.5f, -11.0f, 14.0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -2.0f, 2.25f, 1.75f, -0.25f, -6.5f, 20.5f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -2.5f, 0.5f, 4.0f, 0f, -104.0f, 61.0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, -1.0f, 1.0f, 3.5f, 1.5f, -8.0f, 3.0f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -1.5f, -0.75f, 1.5f, -1.25f, -4.5f, -6.5f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 2.0f, -2.25f, -1.75f, 0.25f, 6.5f, -20.5f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -0.5f, -1.75f, 2.25f, 0.25f, -97.5f, 40.5f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 1.0f, -1.25f, 1.75f, 1.75f, -1.5f, -17.5f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -1.0f, 1.0f, -0.75f, -1.5f, 93.0f, -47.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 2.5f, -0.5f, -4.0f, 0f, 104.0f, -61.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 0.5f, 1.75f, -2.25f, -0.25f, 97.5f, -40.5f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 1.5f, 0.5f, -0.5f, 1.5f, 96.0f, -58.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -2.5f, 0.5f, -0.25f, -3.0f, -3.0f, 11.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 1.0f, -1.0f, -3.5f, -1.5f, 8.0f, -3.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -1.0f, 1.25f, -1.75f, -1.75f, 1.5f, 17.5f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -1.5f, -0.5f, 0.5f, -1.5f, -96.0f, 58.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -0.5f, 2.5f, 2.75f, 2.0f, -2.0f, 9.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 3.0f, 1.0f, -0.5f, 3.5f, 9.0f, -5.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 1.0f, 3.25f, 1.25f, 3.25f, 2.5f, 15.5f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 0.5f, 1.5f, 3.5f, 3.5f, -95.0f, 56.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 2.0f, 2.0f, 3.0f, 5.0f, 1.0f, -2.0f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -4.0f, 2.0f, 0f, -2.75f, -10.0f, -4.0f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, -0.5f, 0.5f, -3.25f, -1.25f, 1.0f, -18.0f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -2.5f, 2.75f, -1.5f, -1.5f, -5.5f, 2.5f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -3.0f, 1.0f, 0.75f, -1.25f, -103.0f, 43.0f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, -3.0f, -7.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, -1.5f, 1.5f, 0.25f, 0.25f, -7.0f, -15.0f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 1.5f, 0.5f, -0.25f, 0f, -6.0f, 2.0f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 5.0f, -1.0f, -3.5f, 1.5f, 5.0f, -12.0f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 3.0f, 1.25f, -1.75f, 1.25f, -1.5f, 8.5f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 2.5f, -0.5f, 0.5f, 1.5f, -99.0f, 49.0f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 1.0f, -1.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 4.0f, 0f, 0f, 3.0f, -3.0f, -9.0f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, -1.75f, 1.0f, -1.0f, -0.75f, 3.0f, 23.0f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 1.75f, -0.5f, -4.25f, 0.75f, 14.0f, 9.0f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, -0.25f, 1.75f, -2.5f, 0.5f, 7.5f, 29.5f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, -0.75f, 0f, -0.25f, 0.75f, -90.0f, 70.0f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 10.0f, 20.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 0.75f, 0.5f, -0.75f, 2.25f, 6.0f, 12.0f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f, 1.5f, -0.5f, 0.25f, 2.0f, 7.0f, -3.0f, 0.5f, -1.5f, 1.75f, -4.0f, -13.0f, 12.0f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f, -2.0f, 1.0f, 3.5f, 0.5f, -4.0f, 11.0f, 4.0f, -3.0f, -1.5f, -2.5f, -2.0f, -2.0f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f, 0f, -1.25f, 1.75f, 0.75f, 2.5f, -9.5f, 2.0f, -0.75f, 0.25f, -2.75f, -8.5f, 18.5f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f, 0.5f, 0.5f, -0.5f, 0.5f, 100.0f, -50.0f, 1.5f, -2.5f, 2.5f, -2.5f, -106.0f, 59.0f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, -6.0f, 9.0f, -1.0f, 0f, 0f, -1.0f, 4.0f, 8.0f, 3.0f, -2.0f, 2.0f, -1.0f, -10.0f, 1.0f)]
        public void Matrix3X2_Subtract_Pairs_ReturnsComponentDifferences(float a11,float a12,float a21,float a22,float a31,float a32,float b11,float b12,float b21,float b22,float b31,float b32,float e11,float e12,float e21,float e22,float e31,float e32)
        {
            Matrix3X2 r=new Matrix3X2(a11,a12,a21,a22,a31,a32)-new Matrix3X2(b11,b12,b21,b22,b31,b32);
            Assert.Equal(e11,r.M11,3);
            Assert.Equal(e12,r.M12,3);
            Assert.Equal(e21,r.M21,3);
            Assert.Equal(e22,r.M22,3);
            Assert.Equal(e31,r.M31,3);
            Assert.Equal(e32,r.M32,3);
        }

        /// <summary>Checks determinant, scale matrix creation and matrix negation.</summary>
        [Theory]
        [InlineData(1.5f, -0.5f, 0.25f, 2.0f, 3.125f, 1.5f, 2.0f, -1.5f, -1.0f)]
        [InlineData(-2.0f, 1.0f, 3.5f, 0.5f, -4.5f, -2.0f, 0.5f, 2.0f, -1.0f)]
        [InlineData(0f, -1.25f, 1.75f, 0.75f, 2.1875f, 0f, 0.75f, 0f, -1.0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f, 0.5f, 0.5f, 0.5f, -0.5f, -1.0f)]
        [InlineData(-1.0f, 0f, 0f, -1.0f, 1.0f, -1.0f, -1.0f, 1.0f, -1.0f)]
        [InlineData(1.0f, 2.0f, 3.0f, 4.0f, -2.0f, 1.0f, 4.0f, -1.0f, -1.0f)]
        [InlineData(-2.5f, 1.5f, 0.25f, -0.75f, 1.5f, -2.5f, -0.75f, 2.5f, -1.0f)]
        [InlineData(3.0f, 0f, 0f, 2.0f, 6.0f, 3.0f, 2.0f, -3.0f, -1.0f)]
        [InlineData(-0.25f, 0.5f, -0.75f, 1.25f, 0.0625f, -0.25f, 1.25f, 0.25f, -1.0f)]
        [InlineData(2.0f, -2.0f, 2.0f, -2.0f, 0f, 2.0f, -2.0f, -2.0f, -1.0f)]
        public void Matrix3X2_DeterminantAndNegation_SignedMatrices_ReturnsExpectedValues(float m11,float m12,float m21,float m22,float determinant,float scaleM11,float scaleM22,float negM11,float negM32)
        {
            Matrix3X2 m=new Matrix3X2(m11,m12,m21,m22,m31:0f,m32:1f);
            Assert.Equal(determinant,m.GetDeterminant(),3);
            Matrix3X2 scaled=Matrix3X2.CreateScale(m11,m22);
            Assert.Equal(scaleM11,scaled.M11,4);
            Assert.Equal(scaleM22,scaled.M22,4);
            Matrix3X2 neg=-m;
            Assert.Equal(negM11,neg.M11,4);
            Assert.Equal(negM32,neg.M32,4);
        }

        /// <summary>Reads and writes every Matrix4X4 indexer cell and rejects out-of-range indices.</summary>
        [Theory]
        [InlineData(0, 0, 1.25f, 0)]
        [InlineData(0, 1, 2.5f, 1)]
        [InlineData(0, 2, 3.75f, 2)]
        [InlineData(0, 3, 5.0f, 3)]
        [InlineData(1, 0, 6.25f, 4)]
        [InlineData(1, 1, 7.5f, 5)]
        [InlineData(1, 2, 8.75f, 6)]
        [InlineData(1, 3, 10.0f, 7)]
        [InlineData(2, 0, 11.25f, 8)]
        [InlineData(2, 1, 12.5f, 9)]
        [InlineData(2, 2, 13.75f, 10)]
        [InlineData(2, 3, 15.0f, 11)]
        [InlineData(3, 0, 16.25f, 12)]
        [InlineData(3, 1, 17.5f, 13)]
        [InlineData(3, 2, 18.75f, 14)]
        [InlineData(3, 3, 20.0f, 15)]
        public void Matrix4X4_Indexer_AllRowsAndColumns_RoundTripsValues(int row,int column,float value,int seed)
        {
            Matrix4X4 m=new Matrix4X4(1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16);
            m[row,column]=value;
            Assert.Equal(value,m[row,column],4);
            Assert.Throws<CustomIndexOutOfRangeException>(()=>_ = m[4,0]);
            Assert.Throws<CustomIndexOutOfRangeException>(()=>_ = m[0,-1]);
        }

        /// <summary>Rejects negative and upper-bound Matrix4X4 indexer coordinates for read and write.</summary>
        [Theory]
        [InlineData(-1, 0)]
        [InlineData(0, -1)]
        [InlineData(4, 0)]
        [InlineData(0, 4)]
        [InlineData(4, 4)]
        [InlineData(-1, -1)]
        public void Matrix4X4_Indexer_InvalidCoordinates_Throw(int row,int column)
        {
            Matrix4X4 m=Matrix4X4.Identity;
            Assert.Throws<CustomIndexOutOfRangeException>(()=>{ float x=m[row,column]; });
            Assert.Throws<CustomIndexOutOfRangeException>(()=>{ m[row,column]=5f; });
        }

        /// <summary>Builds translation matrices and verifies translation entries and identity diagonal.</summary>
        [Theory]
        [InlineData(0f, 0f, 0f)]
        [InlineData(1.0f, 2.0f, 3.0f)]
        [InlineData(-5.0f, 7.0f, -9.0f)]
        [InlineData(100.0f, -50.0f, 25.0f)]
        [InlineData(0.5f, -0.25f, 0.75f)]
        public void Matrix4X4_CreateTranslation_PlacesVectorInFourthRow(float x,float y,float z)
        {
            Matrix4X4 m=Matrix4X4.CreateTranslation(new Vector3F(x,y,z));
            Assert.Equal(x,m.M41,4);
            Assert.Equal(y,m.M42,4);
            Assert.Equal(z,m.M43,4);
            Assert.Equal(1f,m.M11,4);
            Assert.Equal(1f,m.M44,4);
        }

        /// <summary>Creates Z rotation matrices for zero, right-angle and full-turn inputs.</summary>
        [Theory]
        [InlineData(0f, 1.0f, 0f)]
        [InlineData(0.5f, 0.87758255f, 0.47942555f)]
        [InlineData(-0.5f, 0.87758255f, -0.47942555f)]
        [InlineData(1.0f, 0.540302277f, 0.841470957f)]
        [InlineData(1.57079637f, -7.32051006e-08f, 1.0f)]
        [InlineData(3.14159274f, -1.0f, -4.64102072e-08f)]
        [InlineData(-1.57079637f, -7.32051006e-08f, -1.0f)]
        [InlineData(6.28318548f, 1.0f, 1.92820409e-07f)]
        public void Matrix4X4_CreateRotationZ_Angles_EmbedsCosineAndSine(float radians,float cos,float sin)
        {
            Matrix4X4 m=Matrix4X4.CreateRotationZ(radians);
            Assert.Equal(cos,m.M11,3);
            Assert.Equal(sin,m.M12,3);
            Assert.Equal(-sin,m.M21,3);
            Assert.Equal(cos,m.M22,3);
            Assert.Equal(1f,m.M44,4);
        }

        /// <summary>Creates X rotation matrices around the right-hand axis.</summary>
        [Theory]
        [InlineData(0f, 1.0f, 0f)]
        [InlineData(0.5f, 0.87758255f, 0.47942555f)]
        [InlineData(-0.5f, 0.87758255f, -0.47942555f)]
        [InlineData(1.0f, 0.540302277f, 0.841470957f)]
        [InlineData(1.57079637f, -7.32051006e-08f, 1.0f)]
        [InlineData(3.14159274f, -1.0f, -4.64102072e-08f)]
        [InlineData(-1.57079637f, -7.32051006e-08f, -1.0f)]
        public void Matrix4X4_CreateRotationX_Angles_EmbedsCosineAndSine(float radians,float cos,float sin)
        {
            Matrix4X4 m=Matrix4X4.CreateRotationX(radians);
            Assert.Equal(cos,m.M22,3);
            Assert.Equal(sin,m.M23,3);
            Assert.Equal(-sin,m.M32,3);
            Assert.Equal(cos,m.M33,3);
            Assert.Equal(1f,m.M11,4);
        }

        /// <summary>Multiplies concrete 4x4 matrices and verifies sampled product entries.</summary>
        [Theory]
        [InlineData(0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -5.0f, 2.0f, -2.0f, 5.0f, -2.0f, 5.0f, 1.0f, -3.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -5.0f, 2.0f, -2.0f, 5.0f, -2.0f, 5.0f, 1.0f, -3.0f, -25.0f, 5.0f, 13.0f, 10.0f, 18.0f, -11.0f, 26.0f, -36.0f, 6.0f, 39.0f, -16.0f, -16.0f, 16.0f, -10.0f, -36.0f, 26.0f)]
        [InlineData(0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -5.0f, 2.0f, -2.0f, 5.0f, -2.0f, 5.0f, 1.0f, -3.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, 9.0f, -27.0f, 14.0f, 11.0f, 24.0f, 17.0f, -34.0f, 25.0f, -16.0f, 6.0f, -16.0f, -16.0f, -34.0f, 17.0f, 24.0f, -35.0f)]
        [InlineData(0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -5.0f, 2.0f, -2.0f, 5.0f, -2.0f, 5.0f, 1.0f, -3.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 10.0f, 7.0f, -29.0f, 12.0f, -36.0f, -10.0f, 16.0f, -35.0f, -16.0f, 39.0f, 6.0f, -16.0f, 26.0f, -11.0f, 18.0f, 25.0f)]
        [InlineData(0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -5.0f, 2.0f, -2.0f, 5.0f, -2.0f, 5.0f, 1.0f, -3.0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 11.0f, -25.0f, 5.0f, 13.0f, 25.0f, 18.0f, -11.0f, 26.0f, -16.0f, 6.0f, 39.0f, -16.0f, -35.0f, 16.0f, -10.0f, -36.0f)]
        [InlineData(0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -5.0f, 2.0f, -2.0f, 5.0f, -2.0f, 5.0f, 1.0f, -3.0f, -2.0f, 5.0f, 1.0f, -3.0f, 1.0f, -3.0f, 4.0f, 0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, 12.0f, 9.0f, -27.0f, 14.0f, -35.0f, 24.0f, 17.0f, -34.0f, -16.0f, -16.0f, 6.0f, -16.0f, 25.0f, -34.0f, 17.0f, 24.0f)]
        [InlineData(5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -5.0f, 2.0f, -2.0f, 5.0f, -2.0f, 5.0f, 1.0f, -3.0f, 10.0f, -7.0f, 20.0f, -30.0f, 20.0f, -12.0f, -33.0f, 23.0f, -25.0f, 5.0f, 13.0f, 10.0f, 18.0f, -11.0f, 26.0f, -36.0f)]
        [InlineData(5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, 34.0f, 17.0f, -44.0f, 27.0f, -39.0f, 17.0f, 29.0f, -36.0f, 9.0f, -27.0f, 14.0f, 11.0f, 24.0f, 17.0f, -34.0f, 25.0f)]
        [InlineData(5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, -30.0f, -14.0f, 24.0f, -37.0f, 23.0f, -9.0f, 14.0f, 26.0f, 10.0f, 7.0f, -29.0f, 12.0f, -36.0f, -10.0f, 16.0f, -35.0f)]
        [InlineData(5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 27.0f, 10.0f, -7.0f, 20.0f, -36.0f, 20.0f, -12.0f, -33.0f, 11.0f, -25.0f, 5.0f, 13.0f, 25.0f, 18.0f, -11.0f, 26.0f)]
        [InlineData(5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -2.0f, 5.0f, 1.0f, -3.0f, 1.0f, -3.0f, 4.0f, 0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -37.0f, 34.0f, 17.0f, -44.0f, 26.0f, -39.0f, 17.0f, 29.0f, 12.0f, 9.0f, -27.0f, 14.0f, -35.0f, 24.0f, 17.0f, -34.0f)]
        [InlineData(-1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -5.0f, 2.0f, -2.0f, 5.0f, -2.0f, 5.0f, 1.0f, -3.0f, -21.0f, 3.0f, 16.0f, 7.0f, -33.0f, 9.0f, 7.0f, 16.0f, 10.0f, -7.0f, 20.0f, -30.0f, 20.0f, -12.0f, -33.0f, 23.0f)]
        [InlineData(-1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, 4.0f, -27.0f, 19.0f, 10.0f, 19.0f, -27.0f, 4.0f, 13.0f, 34.0f, 17.0f, -44.0f, 27.0f, -39.0f, 17.0f, 29.0f, -36.0f)]
        [InlineData(-1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 7.0f, 9.0f, -33.0f, 13.0f, 16.0f, 3.0f, -21.0f, 10.0f, -30.0f, -14.0f, 24.0f, -37.0f, 23.0f, -9.0f, 14.0f, 26.0f)]
        [InlineData(-1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 10.0f, -21.0f, 3.0f, 16.0f, 13.0f, -33.0f, 9.0f, 7.0f, 27.0f, 10.0f, -7.0f, 20.0f, -36.0f, 20.0f, -12.0f, -33.0f)]
        [InlineData(-1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, -2.0f, 5.0f, 1.0f, -3.0f, 1.0f, -3.0f, 4.0f, 0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, 13.0f, 4.0f, -27.0f, 19.0f, 10.0f, 19.0f, -27.0f, 4.0f, -37.0f, 34.0f, 17.0f, -44.0f, 26.0f, -39.0f, 17.0f, 29.0f)]
        [InlineData(4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -5.0f, 2.0f, -2.0f, 5.0f, -2.0f, 5.0f, 1.0f, -3.0f, 14.0f, -9.0f, 23.0f, -33.0f, 24.0f, -14.0f, -30.0f, 20.0f, -21.0f, 3.0f, 16.0f, 7.0f, -33.0f, 9.0f, 7.0f, 16.0f)]
        [InlineData(4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, 29.0f, 17.0f, -39.0f, 26.0f, -44.0f, 17.0f, 34.0f, -37.0f, 4.0f, -27.0f, 19.0f, 10.0f, 19.0f, -27.0f, 4.0f, 13.0f)]
        [InlineData(4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, -33.0f, -12.0f, 20.0f, -36.0f, 20.0f, -7.0f, 10.0f, 27.0f, 7.0f, 9.0f, -33.0f, 13.0f, 16.0f, 3.0f, -21.0f, 10.0f)]
        [InlineData(4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 26.0f, 14.0f, -9.0f, 23.0f, -37.0f, 24.0f, -14.0f, -30.0f, 10.0f, -21.0f, 3.0f, 16.0f, 13.0f, -33.0f, 9.0f, 7.0f)]
        [InlineData(4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, -2.0f, 5.0f, 1.0f, -3.0f, 1.0f, -3.0f, 4.0f, 0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -36.0f, 29.0f, 17.0f, -39.0f, 27.0f, -44.0f, 17.0f, 34.0f, 13.0f, 4.0f, -27.0f, 19.0f, 10.0f, 19.0f, -27.0f, 4.0f)]
        [InlineData(-2.0f, 5.0f, 1.0f, -3.0f, 1.0f, -3.0f, 4.0f, 0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -5.0f, 2.0f, -2.0f, 5.0f, -2.0f, 5.0f, 1.0f, -3.0f, 16.0f, -10.0f, -36.0f, 26.0f, -29.0f, 7.0f, 10.0f, 13.0f, 14.0f, -9.0f, 23.0f, -33.0f, 24.0f, -14.0f, -30.0f, 20.0f)]
        [InlineData(-2.0f, 5.0f, 1.0f, -3.0f, 1.0f, -3.0f, 4.0f, 0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 0f, -4.0f, 3.0f, -1.0f, 3.0f, -1.0f, -5.0f, 2.0f, -34.0f, 17.0f, 24.0f, -35.0f, 14.0f, -27.0f, 9.0f, 12.0f, 29.0f, 17.0f, -39.0f, 26.0f, -44.0f, 17.0f, 34.0f, -37.0f)]
        [InlineData(-2.0f, 5.0f, 1.0f, -3.0f, 1.0f, -3.0f, 4.0f, 0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, 5.0f, 1.0f, -3.0f, 4.0f, -3.0f, 4.0f, 0f, -4.0f, 26.0f, -11.0f, 18.0f, 25.0f, 13.0f, 5.0f, -25.0f, 11.0f, -33.0f, -12.0f, 20.0f, -36.0f, 20.0f, -7.0f, 10.0f, 27.0f)]
        [InlineData(-2.0f, 5.0f, 1.0f, -3.0f, 1.0f, -3.0f, 4.0f, 0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -1.0f, -5.0f, 2.0f, -2.0f, 2.0f, -2.0f, 5.0f, 1.0f, -35.0f, 16.0f, -10.0f, -36.0f, 12.0f, -29.0f, 7.0f, 10.0f, 26.0f, 14.0f, -9.0f, 23.0f, -37.0f, 24.0f, -14.0f, -30.0f)]
        [InlineData(-2.0f, 5.0f, 1.0f, -3.0f, 1.0f, -3.0f, 4.0f, 0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, -2.0f, 5.0f, 1.0f, -3.0f, 1.0f, -3.0f, 4.0f, 0f, 4.0f, 0f, -4.0f, 3.0f, -4.0f, 3.0f, -1.0f, -5.0f, 25.0f, -34.0f, 17.0f, 24.0f, 11.0f, 14.0f, -27.0f, 9.0f, -36.0f, 29.0f, 17.0f, -39.0f, 27.0f, -44.0f, 17.0f, 34.0f)]
        public void Matrix4X4_Multiply_SmallIntegerMatrices_ReturnsMatrixProduct(float a11,float a12,float a13,float a14,float a21,float a22,float a23,float a24,float a31,float a32,float a33,float a34,float a41,float a42,float a43,float a44,float b11,float b12,float b13,float b14,float b21,float b22,float b23,float b24,float b31,float b32,float b33,float b34,float b41,float b42,float b43,float b44,float e11,float e12,float e13,float e14,float e21,float e22,float e23,float e24,float e31,float e32,float e33,float e34,float e41,float e42,float e43,float e44)
        {
            Matrix4X4 a=new Matrix4X4(a11,a12,a13,a14,a21,a22,a23,a24,a31,a32,a33,a34,a41,a42,a43,a44);
            Matrix4X4 b=new Matrix4X4(b11,b12,b13,b14,b21,b22,b23,b24,b31,b32,b33,b34,b41,b42,b43,b44);
            Matrix4X4 r=a*b;
            Assert.Equal(e11,r.M11,2);
            Assert.Equal(e12,r.M12,2);
            Assert.Equal(e21,r.M21,2);
            Assert.Equal(e22,r.M22,2);
            Assert.Equal(e33,r.M33,2);
            Assert.Equal(e34,r.M34,2);
            Assert.Equal(e41,r.M41,2);
            Assert.Equal(e44,r.M44,2);
        }

        /// <summary>Transforms vectors through 4x4 matrix scenario 0, separating translation and normal transforms.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, -3.4375f, 7.25f, -10.4375f, 10.25f)]
        [InlineData(-2.0f, 5.0f, 5.25f, 8.0f, -1.75f, 11.0f)]
        [InlineData(-1.0f, -1.0f, 5.25f, -4.5f, -1.75f, -1.5f)]
        [InlineData(0f, 0f, 7.0f, -3.0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, 7.875f, -2.25f, 0.875f, 0.75f)]
        [InlineData(1.0f, -2.0f, 8.0f, -7.5f, 1.0f, -4.5f)]
        [InlineData(3.5f, -1.5f, 11.875f, -7.75f, 4.875f, -4.75f)]
        [InlineData(-10.0f, 2.0f, -7.5f, 6.0f, -14.5f, 9.0f)]
        [InlineData(25.0f, -12.0f, 41.5f, -39.5f, 34.5f, -36.5f)]
        [InlineData(100.0f, -50.0f, 144.5f, -153.0f, 137.5f, -150.0f)]
        [InlineData(0.25f, -0.75f, 7.1875f, -4.625f, 0.1875f, -1.625f)]
        [InlineData(4.0f, 8.0f, 15.0f, 11.0f, 8.0f, 14.0f)]
        [InlineData(-0.5f, 0.25f, 6.3125f, -2.25f, -0.6875f, 0.75f)]
        [InlineData(2.0f, -3.0f, 9.25f, -10.0f, 2.25f, -7.0f)]
        public void Vector2Transform_Matrix4X4_0_MapsPositionAndNormal(float x,float y,float ex,float ey,float nx,float ny)
        {
            Matrix4X4 m=new Matrix4X4(1.5f,-0.5f,0,0,0.25f,2.0f,0,0,0,0,1,0,7.0f,-3.0f,0,1);
            Vector2F p=Vector2F.Transform(new Vector2F(x,y),m);
            Assert.Equal(ex,p.X,3);
            Assert.Equal(ey,p.Y,3);
            Vector2F n=Vector2F.TransformNormal(new Vector2F(x,y),m);
            Assert.Equal(nx,n.X,3);
            Assert.Equal(ny,n.Y,3);
        }

        /// <summary>Transforms vectors through 4x4 matrix scenario 1, separating translation and normal transforms.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, 22.375f, 5.125f, 26.375f, -5.875f)]
        [InlineData(-2.0f, 5.0f, 17.5f, 11.5f, 21.5f, 0.5f)]
        [InlineData(-1.0f, -1.0f, -5.5f, 9.5f, -1.5f, -1.5f)]
        [InlineData(0f, 0f, -4.0f, 11.0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, -3.25f, 11.75f, 0.75f, 0.75f)]
        [InlineData(1.0f, -2.0f, -13.0f, 11.0f, -9.0f, 0f)]
        [InlineData(3.5f, -1.5f, -16.25f, 13.75f, -12.25f, 2.75f)]
        [InlineData(-10.0f, 2.0f, 23.0f, 2.0f, 27.0f, -9.0f)]
        [InlineData(25.0f, -12.0f, -96.0f, 30.0f, -92.0f, 19.0f)]
        [InlineData(100.0f, -50.0f, -379.0f, 86.0f, -375.0f, 75.0f)]
        [InlineData(0.25f, -0.75f, -7.125f, 10.875f, -3.125f, -0.125f)]
        [InlineData(4.0f, 8.0f, 16.0f, 19.0f, 20.0f, 8.0f)]
        [InlineData(-0.5f, 0.25f, -2.125f, 10.625f, 1.875f, -0.375f)]
        [InlineData(2.0f, -3.0f, -18.5f, 11.5f, -14.5f, 0.5f)]
        public void Vector2Transform_Matrix4X4_1_MapsPositionAndNormal(float x,float y,float ex,float ey,float nx,float ny)
        {
            Matrix4X4 m=new Matrix4X4(-2.0f,1.0f,0,0,3.5f,0.5f,0,0,0,0,1,0,-4.0f,11.0f,0,1);
            Vector2F p=Vector2F.Transform(new Vector2F(x,y),m);
            Assert.Equal(ex,p.X,3);
            Assert.Equal(ey,p.Y,3);
            Vector2F n=Vector2F.TransformNormal(new Vector2F(x,y),m);
            Assert.Equal(nx,n.X,3);
            Assert.Equal(ny,n.Y,3);
        }

        /// <summary>Transforms vectors through 4x4 matrix scenario 2, separating translation and normal transforms.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, 8.1875f, 2.3125f, 5.6875f, 11.8125f)]
        [InlineData(-2.0f, 5.0f, 11.25f, -3.25f, 8.75f, 6.25f)]
        [InlineData(-1.0f, -1.0f, 0.75f, -9.0f, -1.75f, 0.5f)]
        [InlineData(0f, 0f, 2.5f, -9.5f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, 3.375f, -9.75f, 0.875f, -0.25f)]
        [InlineData(1.0f, -2.0f, -1.0f, -12.25f, -3.5f, -2.75f)]
        [InlineData(3.5f, -1.5f, -0.125f, -15.0f, -2.625f, -5.5f)]
        [InlineData(-10.0f, 2.0f, 6.0f, 4.5f, 3.5f, 14.0f)]
        [InlineData(25.0f, -12.0f, -18.5f, -49.75f, -21.0f, -40.25f)]
        [InlineData(100.0f, -50.0f, -85.0f, -172.0f, -87.5f, -162.5f)]
        [InlineData(0.25f, -0.75f, 1.1875f, -10.375f, -1.3125f, -0.875f)]
        [InlineData(4.0f, 8.0f, 16.5f, -8.5f, 14.0f, 1.0f)]
        [InlineData(-0.5f, 0.25f, 2.9375f, -8.6875f, 0.4375f, 0.8125f)]
        [InlineData(2.0f, -3.0f, -2.75f, -14.25f, -5.25f, -4.75f)]
        public void Vector2Transform_Matrix4X4_2_MapsPositionAndNormal(float x,float y,float ex,float ey,float nx,float ny)
        {
            Matrix4X4 m=new Matrix4X4(0f,-1.25f,0,0,1.75f,0.75f,0,0,0,0,1,0,2.5f,-9.5f,0,1);
            Vector2F p=Vector2F.Transform(new Vector2F(x,y),m);
            Assert.Equal(ex,p.X,3);
            Assert.Equal(ey,p.Y,3);
            Vector2F n=Vector2F.TransformNormal(new Vector2F(x,y),m);
            Assert.Equal(nx,n.X,3);
            Assert.Equal(ny,n.Y,3);
        }

        /// <summary>Transforms vectors through 4x4 matrix scenario 3, separating translation and normal transforms.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, 94.625f, -52.125f, -5.375f, -2.125f)]
        [InlineData(-2.0f, 5.0f, 96.5f, -48.5f, -3.5f, 1.5f)]
        [InlineData(-1.0f, -1.0f, 100.0f, -51.0f, 0f, -1.0f)]
        [InlineData(0f, 0f, 100.0f, -50.0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, 100.0f, -49.5f, 0f, 0.5f)]
        [InlineData(1.0f, -2.0f, 101.5f, -50.5f, 1.5f, -0.5f)]
        [InlineData(3.5f, -1.5f, 102.5f, -49.0f, 2.5f, 1.0f)]
        [InlineData(-10.0f, 2.0f, 94.0f, -54.0f, -6.0f, -4.0f)]
        [InlineData(25.0f, -12.0f, 118.5f, -43.5f, 18.5f, 6.5f)]
        [InlineData(100.0f, -50.0f, 175.0f, -25.0f, 75.0f, 25.0f)]
        [InlineData(0.25f, -0.75f, 100.5f, -50.25f, 0.5f, -0.25f)]
        [InlineData(4.0f, 8.0f, 98.0f, -44.0f, -2.0f, 6.0f)]
        [InlineData(-0.5f, 0.25f, 99.625f, -50.125f, -0.375f, -0.125f)]
        [InlineData(2.0f, -3.0f, 102.5f, -50.5f, 2.5f, -0.5f)]
        public void Vector2Transform_Matrix4X4_3_MapsPositionAndNormal(float x,float y,float ex,float ey,float nx,float ny)
        {
            Matrix4X4 m=new Matrix4X4(0.5f,0.5f,0,0,-0.5f,0.5f,0,0,0,0,1,0,100.0f,-50.0f,0,1);
            Vector2F p=Vector2F.Transform(new Vector2F(x,y),m);
            Assert.Equal(ex,p.X,3);
            Assert.Equal(ey,p.Y,3);
            Vector2F n=Vector2F.TransformNormal(new Vector2F(x,y),m);
            Assert.Equal(nx,n.X,3);
            Assert.Equal(ny,n.Y,3);
        }

        /// <summary>Transforms vectors through 4x4 matrix scenario 4, separating translation and normal transforms.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, 11.5f, 4.75f, 7.5f, -3.25f)]
        [InlineData(-2.0f, 5.0f, 6.0f, 3.0f, 2.0f, -5.0f)]
        [InlineData(-1.0f, -1.0f, 5.0f, 9.0f, 1.0f, 1.0f)]
        [InlineData(0f, 0f, 4.0f, 8.0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, 3.5f, 7.5f, -0.5f, -0.5f)]
        [InlineData(1.0f, -2.0f, 3.0f, 10.0f, -1.0f, 2.0f)]
        [InlineData(3.5f, -1.5f, 0.5f, 9.5f, -3.5f, 1.5f)]
        [InlineData(-10.0f, 2.0f, 14.0f, 6.0f, 10.0f, -2.0f)]
        [InlineData(25.0f, -12.0f, -21.0f, 20.0f, -25.0f, 12.0f)]
        [InlineData(100.0f, -50.0f, -96.0f, 58.0f, -100.0f, 50.0f)]
        [InlineData(0.25f, -0.75f, 3.75f, 8.75f, -0.25f, 0.75f)]
        [InlineData(4.0f, 8.0f, 0f, 0f, -4.0f, -8.0f)]
        [InlineData(-0.5f, 0.25f, 4.5f, 7.75f, 0.5f, -0.25f)]
        [InlineData(2.0f, -3.0f, 2.0f, 11.0f, -2.0f, 3.0f)]
        public void Vector2Transform_Matrix4X4_4_MapsPositionAndNormal(float x,float y,float ex,float ey,float nx,float ny)
        {
            Matrix4X4 m=new Matrix4X4(-1.0f,0f,0,0,0f,-1.0f,0,0,0,0,1,0,4.0f,8.0f,0,1);
            Vector2F p=Vector2F.Transform(new Vector2F(x,y),m);
            Assert.Equal(ex,p.X,3);
            Assert.Equal(ey,p.Y,3);
            Vector2F n=Vector2F.TransformNormal(new Vector2F(x,y),m);
            Assert.Equal(nx,n.X,3);
            Assert.Equal(ny,n.Y,3);
        }

        /// <summary>Transforms vectors through 4x4 matrix scenario 5, separating translation and normal transforms.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, 7.25f, 4.0f, 2.25f, -2.0f)]
        [InlineData(-2.0f, 5.0f, 18.0f, 22.0f, 13.0f, 16.0f)]
        [InlineData(-1.0f, -1.0f, 1.0f, 0f, -4.0f, -6.0f)]
        [InlineData(0f, 0f, 5.0f, 6.0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, 7.0f, 9.0f, 2.0f, 3.0f)]
        [InlineData(1.0f, -2.0f, 0f, 0f, -5.0f, -6.0f)]
        [InlineData(3.5f, -1.5f, 4.0f, 7.0f, -1.0f, 1.0f)]
        [InlineData(-10.0f, 2.0f, 1.0f, -6.0f, -4.0f, -12.0f)]
        [InlineData(25.0f, -12.0f, -6.0f, 8.0f, -11.0f, 2.0f)]
        [InlineData(100.0f, -50.0f, -45.0f, 6.0f, -50.0f, 0f)]
        [InlineData(0.25f, -0.75f, 3.0f, 3.5f, -2.0f, -2.5f)]
        [InlineData(4.0f, 8.0f, 33.0f, 46.0f, 28.0f, 40.0f)]
        [InlineData(-0.5f, 0.25f, 5.25f, 6.0f, 0.25f, 0f)]
        [InlineData(2.0f, -3.0f, -2.0f, -2.0f, -7.0f, -8.0f)]
        public void Vector2Transform_Matrix4X4_5_MapsPositionAndNormal(float x,float y,float ex,float ey,float nx,float ny)
        {
            Matrix4X4 m=new Matrix4X4(1.0f,2.0f,0,0,3.0f,4.0f,0,0,0,0,1,0,5.0f,6.0f,0,1);
            Vector2F p=Vector2F.Transform(new Vector2F(x,y),m);
            Assert.Equal(ex,p.X,3);
            Assert.Equal(ey,p.Y,3);
            Vector2F n=Vector2F.TransformNormal(new Vector2F(x,y),m);
            Assert.Equal(nx,n.X,3);
            Assert.Equal(ny,n.Y,3);
        }

        /// <summary>Rotates 2D vectors with quaternion orientation case 0.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, -7.5f, 3.25f)]
        [InlineData(-2.0f, 5.0f, -2.0f, 5.0f)]
        [InlineData(-1.0f, -1.0f, -1.0f, -1.0f)]
        [InlineData(0f, 0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, 0.5f, 0.5f)]
        [InlineData(1.0f, -2.0f, 1.0f, -2.0f)]
        [InlineData(3.5f, -1.5f, 3.5f, -1.5f)]
        [InlineData(-10.0f, 2.0f, -10.0f, 2.0f)]
        [InlineData(25.0f, -12.0f, 25.0f, -12.0f)]
        [InlineData(100.0f, -50.0f, 100.0f, -50.0f)]
        [InlineData(0.25f, -0.75f, 0.25f, -0.75f)]
        [InlineData(4.0f, 8.0f, 4.0f, 8.0f)]
        [InlineData(-0.5f, 0.25f, -0.5f, 0.25f)]
        [InlineData(2.0f, -3.0f, 2.0f, -3.0f)]
        public void Vector2Transform_Quaternion_0_RotatesVector(float x,float y,float ex,float ey)
        {
            Quaternion q=new Quaternion(0f,0f,0f,1.0f);
            Vector2F r=Vector2F.Transform(new Vector2F(x,y),q);
            Assert.Equal(ex,r.X,3);
            Assert.Equal(ey,r.Y,3);
        }

        /// <summary>Rotates 2D vectors with quaternion orientation case 1.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, -3.25f, -7.5f)]
        [InlineData(-2.0f, 5.0f, -5.0f, -2.0f)]
        [InlineData(-1.0f, -1.0f, 1.0f, -1.0f)]
        [InlineData(0f, 0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.5f)]
        [InlineData(1.0f, -2.0f, 2.0f, 1.0f)]
        [InlineData(3.5f, -1.5f, 1.5f, 3.5f)]
        [InlineData(-10.0f, 2.0f, -2.0f, -10.0f)]
        [InlineData(25.0f, -12.0f, 12.0f, 25.0f)]
        [InlineData(100.0f, -50.0f, 50.0f, 100.0f)]
        [InlineData(0.25f, -0.75f, 0.75f, 0.25f)]
        [InlineData(4.0f, 8.0f, -8.0f, 4.0f)]
        [InlineData(-0.5f, 0.25f, -0.25f, -0.5f)]
        [InlineData(2.0f, -3.0f, 3.0f, 2.0f)]
        public void Vector2Transform_Quaternion_1_RotatesVector(float x,float y,float ex,float ey)
        {
            Quaternion q=new Quaternion(0f,0f,0.707106769f,0.707106769f);
            Vector2F r=Vector2F.Transform(new Vector2F(x,y),q);
            Assert.Equal(ex,r.X,3);
            Assert.Equal(ey,r.Y,3);
        }

        /// <summary>Rotates 2D vectors with quaternion orientation case 2.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, -7.60139847f, -3.00520372f)]
        [InlineData(-2.0f, 5.0f, -4.94974756f, 2.12132072f)]
        [InlineData(-1.0f, -1.0f, -5.96046448e-08f, -1.41421366f)]
        [InlineData(0f, 0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, 2.98023224e-08f, 0.707106829f)]
        [InlineData(1.0f, -2.0f, 2.12132025f, -0.707106888f)]
        [InlineData(3.5f, -1.5f, 3.53553414f, 1.41421354f)]
        [InlineData(-10.0f, 2.0f, -8.48528194f, -5.65685415f)]
        [InlineData(25.0f, -12.0f, 26.1629524f, 9.19238758f)]
        [InlineData(100.0f, -50.0f, 106.066025f, 35.3553352f)]
        [InlineData(0.25f, -0.75f, 0.707106769f, -0.353553414f)]
        [InlineData(4.0f, 8.0f, -2.82842684f, 8.48528194f)]
        [InlineData(-0.5f, 0.25f, -0.530330122f, -0.176776677f)]
        [InlineData(2.0f, -3.0f, 3.53553391f, -0.707106948f)]
        public void Vector2Transform_Quaternion_2_RotatesVector(float x,float y,float ex,float ey)
        {
            Quaternion q=new Quaternion(0f,0f,0.382683426f,0.923879504f);
            Vector2F r=Vector2F.Transform(new Vector2F(x,y),q);
            Assert.Equal(ex,r.X,3);
            Assert.Equal(ey,r.Y,3);
        }

        /// <summary>Rotates 2D vectors with quaternion orientation case 3.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, -3.25000024f, -5.30330038f)]
        [InlineData(-2.0f, 5.0f, -5.0f, -1.4142133f)]
        [InlineData(-1.0f, -1.0f, 1.0f, -0.707106709f)]
        [InlineData(0f, 0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, -0.5f, 0.353553355f)]
        [InlineData(1.0f, -2.0f, 2.0f, 0.70710665f)]
        [InlineData(3.5f, -1.5f, 1.50000012f, 2.47487354f)]
        [InlineData(-10.0f, 2.0f, -2.00000024f, -7.07106686f)]
        [InlineData(25.0f, -12.0f, 12.000001f, 17.6776676f)]
        [InlineData(100.0f, -50.0f, 50.0000038f, 70.7106705f)]
        [InlineData(0.25f, -0.75f, 0.75f, 0.176776648f)]
        [InlineData(4.0f, 8.0f, -8.0f, 2.82842708f)]
        [InlineData(-0.5f, 0.25f, -0.25f, -0.353553355f)]
        [InlineData(2.0f, -3.0f, 3.0f, 1.4142133f)]
        public void Vector2Transform_Quaternion_3_RotatesVector(float x,float y,float ex,float ey)
        {
            Quaternion q=new Quaternion(-0.270598054f,0.270598054f,0.65328145f,0.65328145f);
            Vector2F r=Vector2F.Transform(new Vector2F(x,y),q);
            Assert.Equal(ex,r.X,3);
            Assert.Equal(ey,r.Y,3);
        }

        /// <summary>Rotates 2D vectors with quaternion orientation case 4.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, 0f, -7.5f)]
        [InlineData(-2.0f, 5.0f, 0f, -2.0f)]
        [InlineData(-1.0f, -1.0f, 0f, -1.0f)]
        [InlineData(0f, 0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, 0f, 0.5f)]
        [InlineData(1.0f, -2.0f, 0f, 1.0f)]
        [InlineData(3.5f, -1.5f, 0f, 3.5f)]
        [InlineData(-10.0f, 2.0f, 0f, -10.0f)]
        [InlineData(25.0f, -12.0f, 0f, 25.0f)]
        [InlineData(100.0f, -50.0f, 0f, 100.0f)]
        [InlineData(0.25f, -0.75f, 0f, 0.25f)]
        [InlineData(4.0f, 8.0f, 0f, 4.0f)]
        [InlineData(-0.5f, 0.25f, 0f, -0.5f)]
        [InlineData(2.0f, -3.0f, 0f, 2.0f)]
        public void Vector2Transform_Quaternion_4_RotatesVector(float x,float y,float ex,float ey)
        {
            Quaternion q=new Quaternion(0.5f,0.5f,0.5f,0.5f);
            Vector2F r=Vector2F.Transform(new Vector2F(x,y),q);
            Assert.Equal(ex,r.X,3);
            Assert.Equal(ey,r.Y,3);
        }

        /// <summary>Rotates 2D vectors with quaternion orientation case 5.</summary>
        [Theory]
        [InlineData(-7.5f, 3.25f, -5.68987226f, -3.54633999f)]
        [InlineData(-2.0f, 5.0f, -5.17672682f, 0.60430932f)]
        [InlineData(-1.0f, -1.0f, 0.51034534f, -1.01034534f)]
        [InlineData(0f, 0f, 0f, 0f)]
        [InlineData(0.5f, 0.5f, -0.25517267f, 0.50517267f)]
        [InlineData(1.0f, -2.0f, 2.14569068f, -0.11465466f)]
        [InlineData(3.5f, -1.5f, 2.64051795f, 1.66120863f)]
        [InlineData(-10.0f, 2.0f, -5.52069092f, -5.60345364f)]
        [InlineData(25.0f, -12.0f, 19.9991436f, 11.3836336f)]
        [InlineData(100.0f, -50.0f, 81.7672653f, 44.7845345f)]
        [InlineData(0.25f, -0.75f, 0.757758975f, -0.122413665f)]
        [InlineData(4.0f, 8.0f, -5.58276272f, 5.54138136f)]
        [InlineData(-0.5f, 0.25f, -0.408836335f, -0.22392267f)]
        [InlineData(2.0f, -3.0f, 3.4060359f, 0.14569068f)]
        public void Vector2Transform_Quaternion_5_RotatesVector(float x,float y,float ex,float ey)
        {
            Quaternion q=new Quaternion(0.25f,-0.25f,0.5f,0.76034534f);
            Vector2F r=Vector2F.Transform(new Vector2F(x,y),q);
            Assert.Equal(ex,r.X,3);
            Assert.Equal(ey,r.Y,3);
        }

        /// <summary>Solves 2x2 linear systems with matrix scenario 0.</summary>
        [Theory]
        [InlineData(1.0f, 0f, 1.0f, 0f)]
        [InlineData(0f, 1.0f, 0f, 1.0f)]
        [InlineData(2.0f, 3.0f, 2.0f, 3.0f)]
        [InlineData(-4.0f, 5.0f, -4.0f, 5.0f)]
        [InlineData(0.5f, -1.5f, 0.5f, -1.5f)]
        public void Matrix2X2_0_Solve_LinearSystems(float bx,float by,float ex,float ey)
        {
            Matrix2X2 m=new Matrix2X2(1.0f,0f,0f,1.0f);
            Vector2F x=m.Solve(new Vector2F(bx,by));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Matrix2X2 inv=m.GetInverse(); Assert.True(float.IsFinite(inv.Ex.X)||float.IsInfinity(inv.Ex.X));
        }

        /// <summary>Solves 2x2 linear systems with matrix scenario 1.</summary>
        [Theory]
        [InlineData(1.0f, 0f, 1.0f, -1.0f)]
        [InlineData(0f, 1.0f, -1.0f, 2.0f)]
        [InlineData(2.0f, 3.0f, -1.0f, 4.0f)]
        [InlineData(-4.0f, 5.0f, -9.0f, 14.0f)]
        [InlineData(0.5f, -1.5f, 2.0f, -3.5f)]
        public void Matrix2X2_1_Solve_LinearSystems(float bx,float by,float ex,float ey)
        {
            Matrix2X2 m=new Matrix2X2(2.0f,1.0f,1.0f,1.0f);
            Vector2F x=m.Solve(new Vector2F(bx,by));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Matrix2X2 inv=m.GetInverse(); Assert.True(float.IsFinite(inv.Ex.X)||float.IsInfinity(inv.Ex.X));
        }

        /// <summary>Solves 2x2 linear systems with matrix scenario 2.</summary>
        [Theory]
        [InlineData(1.0f, 0f, 0.200000003f, 0.100000001f)]
        [InlineData(0f, 1.0f, -0.400000006f, 0.300000012f)]
        [InlineData(2.0f, 3.0f, -0.800000012f, 1.10000002f)]
        [InlineData(-4.0f, 5.0f, -2.79999995f, 1.10000002f)]
        [InlineData(0.5f, -1.5f, 0.699999988f, -0.400000006f)]
        public void Matrix2X2_2_Solve_LinearSystems(float bx,float by,float ex,float ey)
        {
            Matrix2X2 m=new Matrix2X2(3.0f,4.0f,-1.0f,2.0f);
            Vector2F x=m.Solve(new Vector2F(bx,by));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Matrix2X2 inv=m.GetInverse(); Assert.True(float.IsFinite(inv.Ex.X)||float.IsInfinity(inv.Ex.X));
        }

        /// <summary>Solves 2x2 linear systems with matrix scenario 3.</summary>
        [Theory]
        [InlineData(1.0f, 0f, 1.60000002f, -0.800000012f)]
        [InlineData(0f, 1.0f, 0.266666681f, 0.533333361f)]
        [InlineData(2.0f, 3.0f, 4.0f, 0f)]
        [InlineData(-4.0f, 5.0f, -5.0666666f, 5.86666679f)]
        [InlineData(0.5f, -1.5f, 0.400000006f, -1.20000005f)]
        public void Matrix2X2_3_Solve_LinearSystems(float bx,float by,float ex,float ey)
        {
            Matrix2X2 m=new Matrix2X2(0.5f,-0.25f,0.75f,1.5f);
            Vector2F x=m.Solve(new Vector2F(bx,by));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Matrix2X2 inv=m.GetInverse(); Assert.True(float.IsFinite(inv.Ex.X)||float.IsInfinity(inv.Ex.X));
        }

        /// <summary>Solves 2x2 linear systems with matrix scenario 4.</summary>
        [Theory]
        [InlineData(1.0f, 0f, 2.5f, 2.0f)]
        [InlineData(0f, 1.0f, 1.5f, 1.0f)]
        [InlineData(2.0f, 3.0f, 9.5f, 7.0f)]
        [InlineData(-4.0f, 5.0f, -2.5f, -3.0f)]
        [InlineData(0.5f, -1.5f, -1.0f, -0.5f)]
        public void Matrix2X2_4_Solve_LinearSystems(float bx,float by,float ex,float ey)
        {
            Matrix2X2 m=new Matrix2X2(-2.0f,3.0f,4.0f,-5.0f);
            Vector2F x=m.Solve(new Vector2F(bx,by));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Matrix2X2 inv=m.GetInverse(); Assert.True(float.IsFinite(inv.Ex.X)||float.IsInfinity(inv.Ex.X));
        }

        /// <summary>Solves 2x2 linear systems with matrix scenario 5.</summary>
        [Theory]
        [InlineData(1.0f, 0f, 0.538461566f, 0.0769230798f)]
        [InlineData(0f, 1.0f, -0.384615391f, 0.230769232f)]
        [InlineData(2.0f, 3.0f, -0.0769230798f, 0.846153855f)]
        [InlineData(-4.0f, 5.0f, -4.07692289f, 0.846153855f)]
        [InlineData(0.5f, -1.5f, 0.846153855f, -0.307692319f)]
        public void Matrix2X2_5_Solve_LinearSystems(float bx,float by,float ex,float ey)
        {
            Matrix2X2 m=new Matrix2X2(1.5f,2.5f,-0.5f,3.5f);
            Vector2F x=m.Solve(new Vector2F(bx,by));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Matrix2X2 inv=m.GetInverse(); Assert.True(float.IsFinite(inv.Ex.X)||float.IsInfinity(inv.Ex.X));
        }

        /// <summary>Solves 2x2 linear systems with matrix scenario 6.</summary>
        [Theory]
        [InlineData(1.0f, 0f, 0.125f, -0.5f)]
        [InlineData(0f, 1.0f, 0.25f, 1.0f)]
        [InlineData(2.0f, 3.0f, 1.0f, 2.0f)]
        [InlineData(-4.0f, 5.0f, 0.75f, 7.0f)]
        [InlineData(0.5f, -1.5f, -0.3125f, -1.75f)]
        public void Matrix2X2_6_Solve_LinearSystems(float bx,float by,float ex,float ey)
        {
            Matrix2X2 m=new Matrix2X2(4.0f,-1.0f,2.0f,0.5f);
            Vector2F x=m.Solve(new Vector2F(bx,by));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Matrix2X2 inv=m.GetInverse(); Assert.True(float.IsFinite(inv.Ex.X)||float.IsInfinity(inv.Ex.X));
        }

        /// <summary>Solves 2x2 linear systems with matrix scenario 7.</summary>
        [Theory]
        [InlineData(1.0f, 0f, 2.0f, -1.5f)]
        [InlineData(0f, 1.0f, -1.0f, 0.5f)]
        [InlineData(2.0f, 3.0f, 1.0f, -1.5f)]
        [InlineData(-4.0f, 5.0f, -13.0f, 8.5f)]
        [InlineData(0.5f, -1.5f, 2.5f, -1.5f)]
        public void Matrix2X2_7_Solve_LinearSystems(float bx,float by,float ex,float ey)
        {
            Matrix2X2 m=new Matrix2X2(-1.0f,-2.0f,-3.0f,-4.0f);
            Vector2F x=m.Solve(new Vector2F(bx,by));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Matrix2X2 inv=m.GetInverse(); Assert.True(float.IsFinite(inv.Ex.X)||float.IsInfinity(inv.Ex.X));
        }

        /// <summary>Solves 3x3 linear systems using Cramer rule for matrix scenario 0.</summary>
        [Theory]
        [InlineData(1.0f, 2.0f, 3.0f, 0.5f, 0.666666687f, 0.75f)]
        [InlineData(-1.0f, 0f, 1.0f, -0.5f, 0f, 0.25f)]
        [InlineData(5.0f, -2.0f, 4.0f, 2.5f, -0.666666687f, 1.0f)]
        [InlineData(0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(2.5f, 1.5f, -0.5f, 1.25f, 0.5f, -0.125f)]
        public void Matrix3X3_0_Solve33_LinearSystem(float bx,float by,float bz,float ex,float ey,float ez)
        {
            Matrix3X3 m=new Matrix3X3(new Vector3F(2.0f,0f,0f),new Vector3F(0f,3.0f,0f),new Vector3F(0f,0f,4.0f));
            Vector3F x=m.Solve33(new Vector3F(bx,by,bz));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Assert.Equal(ez,x.Z,2);
        }

        /// <summary>Solves 3x3 linear systems using Cramer rule for matrix scenario 1.</summary>
        [Theory]
        [InlineData(1.0f, 2.0f, 3.0f, 1.0f, 0f, 0f)]
        [InlineData(-1.0f, 0f, 1.0f, 19.0f, -14.0f, -4.0f)]
        [InlineData(5.0f, -2.0f, 4.0f, -180.0f, 136.0f, 37.0f)]
        [InlineData(0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(2.5f, 1.5f, -0.5f, -27.5f, 20.5f, 6.0f)]
        public void Matrix3X3_1_Solve33_LinearSystem(float bx,float by,float bz,float ex,float ey,float ez)
        {
            Matrix3X3 m=new Matrix3X3(new Vector3F(1.0f,2.0f,3.0f),new Vector3F(0f,1.0f,4.0f),new Vector3F(5.0f,6.0f,0f));
            Vector3F x=m.Solve33(new Vector3F(bx,by,bz));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Assert.Equal(ez,x.Z,2);
        }

        /// <summary>Solves 3x3 linear systems using Cramer rule for matrix scenario 2.</summary>
        [Theory]
        [InlineData(1.0f, 2.0f, 3.0f, 0.5f, 0f, 1.5f)]
        [InlineData(-1.0f, 0f, 1.0f, -0.5f, 0f, 0.5f)]
        [InlineData(5.0f, -2.0f, 4.0f, 5.75f, -6.5f, 5.25f)]
        [InlineData(0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(2.5f, 1.5f, -0.5f, 1.0f, 0.5f, -0.5f)]
        public void Matrix3X3_2_Solve33_LinearSystem(float bx,float by,float bz,float ex,float ey,float ez)
        {
            Matrix3X3 m=new Matrix3X3(new Vector3F(2.0f,1.0f,0f),new Vector3F(1.0f,2.0f,1.0f),new Vector3F(0f,1.0f,2.0f));
            Vector3F x=m.Solve33(new Vector3F(bx,by,bz));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Assert.Equal(ez,x.Z,2);
        }

        /// <summary>Solves 3x3 linear systems using Cramer rule for matrix scenario 3.</summary>
        [Theory]
        [InlineData(1.0f, 2.0f, 3.0f, 1.75f, 0.916666687f, 1.20833337f)]
        [InlineData(-1.0f, 0f, 1.0f, 0.25f, -0.25f, 0.125f)]
        [InlineData(5.0f, -2.0f, 4.0f, 0f, 1.66666663f, 1.83333337f)]
        [InlineData(0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(2.5f, 1.5f, -0.5f, 0.625f, 1.04166663f, 0.395833343f)]
        public void Matrix3X3_3_Solve33_LinearSystem(float bx,float by,float bz,float ex,float ey,float ez)
        {
            Matrix3X3 m=new Matrix3X3(new Vector3F(-1.0f,2.0f,0f),new Vector3F(3.0f,1.0f,-2.0f),new Vector3F(0f,-2.0f,4.0f));
            Vector3F x=m.Solve33(new Vector3F(bx,by,bz));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Assert.Equal(ez,x.Z,2);
        }

        /// <summary>Solves 3x3 linear systems using Cramer rule for matrix scenario 4.</summary>
        [Theory]
        [InlineData(1.0f, 2.0f, 3.0f, 1.66666663f, 0.666666687f, -0.333333343f)]
        [InlineData(-1.0f, 0f, 1.0f, 1.0f, 0f, -1.0f)]
        [InlineData(5.0f, -2.0f, 4.0f, 1.0f, -0.666666687f, 2.0f)]
        [InlineData(0f, 0f, 0f, 0f, 0f, 0f)]
        [InlineData(2.5f, 1.5f, -0.5f, -1.16666663f, 0.5f, 1.83333337f)]
        public void Matrix3X3_4_Solve33_LinearSystem(float bx,float by,float bz,float ex,float ey,float ez)
        {
            Matrix3X3 m=new Matrix3X3(new Vector3F(1.0f,0f,2.0f),new Vector3F(0f,3.0f,0f),new Vector3F(2.0f,0f,1.0f));
            Vector3F x=m.Solve33(new Vector3F(bx,by,bz));
            Assert.Equal(ex,x.X,2);
            Assert.Equal(ey,x.Y,2);
            Assert.Equal(ez,x.Z,2);
        }

    }
}
