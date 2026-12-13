namespace FreqSweeper.UnitTests;

/// <summary>
/// Contains methods that test <see cref="ExampleUnitTestTarget"/>. The name of
/// a test class is the same as the class it tests, but suffixed with "Tests".
/// </summary>
public class ExampleUnitTestTargetTests
{
    /// <summary>
    /// Attach Fact when testing for one specific case.
    /// </summary>
    [Fact]
    public void MethodToTest_ReturnsCorrectValue()
    {
        // Arrange
        var instance = new ExampleUnitTestTarget();

        // Act
        var result = instance.MethodToTest(2.0, 6.0);

        // Assert
        Assert.Equal(3.0, result);
    }

    /// <summary>
    /// Attach Theory when testing for multiple cases. One test case for each
    /// InlineData attribute, where the attributes arguments become the
    /// arguments for the methods parameters.
    /// </summary>
    /// <param name="input"></param>
    /// <param name="output"></param>
    /// <param name="expected"></param>
    [Theory]
    [InlineData(2.0, 6.0, 3.0)]
    [InlineData(5.0, 10.0, 2.0)]
    [InlineData(4.0, 2.0, 0.5)]
    public void MethodToTest_ReturnsCorrectValues(
        double input,
        double output,
        double expected)
    {
        // Arrange
        var instance = new ExampleUnitTestTarget();

        // Act
        var result = instance.MethodToTest(input, output);

        // Assert
        Assert.Equal(expected, result);
    }
}
