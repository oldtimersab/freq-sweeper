using FreqSweeper.Services;

namespace FreqSweeper.UnitTests;

public class FrequencyCalculatorTests
{
    [Fact]
    public void CalculateGain_ReturnsCorrectValue()
    {
        // Arrange
        var calculator = new FrequencyCalculator();

        // Act
        var result = calculator.CalculateGain(2.0, 6.0);

        // Assert
        Assert.Equal(3.0, result);
    }

    [Theory]
    [InlineData(2.0, 6.0, 3.0)]
    [InlineData(5.0, 10.0, 2.0)]
    [InlineData(4.0, 2.0, 0.5)]
    public void CalculateGain_ReturnsCorrectValues(
        double input,
        double output,
        double expected)
    {
        var calculator = new FrequencyCalculator();

        var result = calculator.CalculateGain(input, output);

        Assert.Equal(expected, result);
    }
}
