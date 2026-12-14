namespace FinalProject.Flag
{
    public enum FlagState
    {
        AtCenter = 0,
        Carried = 1,
        Dropped = 2,
        Returning = 3
    }

    public enum FlagEvent
    {
        PickedUp = 0,
        Dropped = 1,
        Returned = 2,
        Captured = 3
    }
}
