using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.StateSpace;

namespace BlokLab.Engine.Tests.StateSpace;

public class CanonicalFormsTests
{
    private static RationalFunction R(string text) => ExprParser.Parse(text).Value!.ToRationalFunction();

    private static RationalMatrix M(params string[][] rows) => new(rows.Select(row => row.Select(R)));

    // 1/(s² + 3s + 2): a = (2, 3), b = (1, 0), d = 0.
    [Fact]
    public void Controllable_OfASecondOrderTransfer_IsTheHandMatrices()
    {
        StateSpaceModel model = CanonicalRealization.Of(R("1/(s^2+3*s+2)"), CanonicalForm.Controllable);

        Assert.Equal(M(["0", "1"], ["-2", "-3"]), model.A);
        Assert.Equal(M(["0"], ["1"]), model.B);
        Assert.Equal(M(["1", "0"]), model.C);
        Assert.Equal(M(["0"]), model.D);
    }

    [Fact]
    public void Observable_IsTheDualOfTheControllableForm()
    {
        StateSpaceModel model = CanonicalRealization.Of(R("1/(s^2+3*s+2)"), CanonicalForm.Observable);

        Assert.Equal(M(["0", "-2"], ["1", "-3"]), model.A);
        Assert.Equal(M(["1"], ["0"]), model.B);
        Assert.Equal(M(["0", "1"]), model.C);
    }

    // (s + 7)/(s + 1) = 1 + 6/(s + 1): d = 1, b₀ = 6, a₀ = 1.
    [Fact]
    public void EqualDegrees_TakeOutTheDirectTerm()
    {
        StateSpaceModel model = CanonicalRealization.Of(R("(s+7)/(s+1)"), CanonicalForm.Controllable);

        Assert.Equal(M(["-1"]), model.A);
        Assert.Equal(M(["1"]), model.B);
        Assert.Equal(M(["6"]), model.C);
        Assert.Equal(M(["1"]), model.D);
    }

    // (s² + s + 1)/(s² + 2s + 3): D = 1, remainder -s - 2, so b = (-2, -1), a = (3, 2).
    [Fact]
    public void ARemainder_GivesTheNumeratorCoefficients()
    {
        StateSpaceModel model = CanonicalRealization.Of(R("(s^2+s+1)/(s^2+2*s+3)"), CanonicalForm.Controllable);

        Assert.Equal(M(["0", "1"], ["-3", "-2"]), model.A);
        Assert.Equal(M(["-2", "-1"]), model.C);
        Assert.Equal(M(["1"]), model.D);
    }

    // (4s + 2)/(2s² + 4s + 6) = (2s + 1)/(s² + 2s + 3): the denominator is made monic first.
    [Fact]
    public void ANonMonicDenominator_IsNormalised()
    {
        StateSpaceModel model = CanonicalRealization.Of(R("(4*s+2)/(2*s^2+4*s+6)"), CanonicalForm.Controllable);

        Assert.Equal(M(["0", "1"], ["-3", "-2"]), model.A);
        Assert.Equal(M(["1", "2"]), model.C);
    }

    [Theory]
    [InlineData("1/(s^2+3*s+2)")]
    [InlineData("(s+7)/(s+1)")]
    [InlineData("(s^2+s+1)/(s^2+2*s+3)")]
    [InlineData("(4*s+2)/(2*s^2+4*s+6)")]
    [InlineData("(s^3+2)/(s^3+s^2+s+1)")]
    [InlineData("(s+1)/((s+1)*(s+2))")]
    [InlineData("5/(s*(s+1)*(s+2)*(s+3))")]
    [InlineData("K/(s^2+2*s+K)")]
    [InlineData("(a*s+b)/(s^2+c*s+d)")]
    public void RoundTrip_TransferToStateSpaceToTransfer_GivesTheSameFunction(string text)
    {
        RationalFunction transfer = R(text);

        foreach (CanonicalForm form in Enum.GetValues<CanonicalForm>())
        {
            Assert.Equal(transfer, CanonicalRealization.Of(transfer, form).Transfer()[0, 0]);
        }
    }

    [Fact]
    public void BothForms_HaveTheSameCharacteristicPolynomial()
    {
        RationalFunction transfer = R("(s+3)/(s^3+4*s^2+5*s+2)");

        RationalFunction controllable = RationalMatrix.SMinusA(CanonicalRealization.Of(transfer, CanonicalForm.Controllable).A, Symbol.S).Determinant();
        RationalFunction observable = RationalMatrix.SMinusA(CanonicalRealization.Of(transfer, CanonicalForm.Observable).A, Symbol.S).Determinant();

        Assert.Equal(R("s^3+4*s^2+5*s+2"), controllable);
        Assert.Equal(controllable, observable);
    }

    [Theory]
    [InlineData("s^2/(s+1)", "niewłaściwa")]
    [InlineData("5", "stałą")]
    [InlineData("1/(s^7+1)", "za wysoki")]
    public void NoRealization_IsAPolishMessage(string text, string fragment) =>
        Assert.Contains(fragment, Assert.Throws<ArgumentException>(() => CanonicalRealization.Of(R(text), CanonicalForm.Controllable)).Message, StringComparison.Ordinal);

    [Fact]
    public void TheZeroTransfer_HasNoRealization() =>
        Assert.Throws<ArgumentException>(() => CanonicalRealization.Of(RationalFunction.Zero, CanonicalForm.Observable));

    [Theory]
    [InlineData(CanonicalForm.Controllable, "Postać sterowalna")]
    [InlineData(CanonicalForm.Observable, "Postać obserwowalna")]
    public void Explanation_HasFourStepsAndIsVerifiedByTheReturn(CanonicalForm form, string title)
    {
        var solution = CanonicalFormsExplainer.Explain(R("(s^2+s+1)/(s^2+2*s+3)"), form);

        Assert.Equal(4, solution.Steps.Length);
        Assert.Equal(title, solution.Steps[^1].Title);
        Assert.Contains("powrót do transmitancji C(sI − A)⁻¹B + D", solution.VerifiedBy);
        Assert.True(solution.Warnings.IsEmpty);
    }
}
