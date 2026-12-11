namespace FreqSweeper.Services;

public class FrequencyCalculator
{
    public double CalculateGain(double input, double output)
    {
        return output / input;
    }
}