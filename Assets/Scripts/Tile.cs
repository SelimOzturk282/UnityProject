using UnityEngine;
namespace ProjeAdin.Core

{

    public enum BuildingType

    {

        None,

        Library,

        Palace,

        Observatory,

        Village,

    }

}
public class Tile : MonoBehaviour

{

    [Header("Görsel Efektler")]

    public GameObject highlightOverlay;



    public int x;

    public int y;



    public ProjeAdin.Core.BuildingType currentBuilding = ProjeAdin.Core.BuildingType.None;

    public GameObject occupyingUnit = null;

    public BuildingStats hostedBuilding = null;



    public bool isRestrictedArea = false;

    public Pawn residentPawn;



    public void Init(int xPos, int yPos)

    {

        x = xPos;

        y = yPos;

    }



    public bool IsOccupied()

    {

        return occupyingUnit != null || currentBuilding != ProjeAdin.Core.BuildingType.None || residentPawn != null;

    }



    public void ToggleHighlight(bool status)

    {

        if (highlightOverlay != null)

        {

            highlightOverlay.SetActive(status);

        }

    }
}