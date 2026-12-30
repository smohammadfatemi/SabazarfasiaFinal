using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
namespace SabaWorkPortal.Models;
public enum InventoryRequestStatus { Draft=1, Submitted=2, Approved=3, Rejected=4, Cancelled=5 }
public enum InventoryReservationStatus { Active=1, Released=2, Consumed=3 }
public sealed class InventoryRequest {
 public int CompanyId{get;set;} public int Id{get;set;}
 [Required,MaxLength(48)] public string RequestNumber{get;set;}="";
 public int WarehouseLocationId{get;set;} [Required,MaxLength(450)] public string RequesterUserId{get;set;}="";
 [Required,MaxLength(300)] public string Purpose{get;set;}=""; public DateTime RequiredByDate{get;set;}
 public InventoryRequestStatus Status{get;set;}=InventoryRequestStatus.Draft; public DateTime CreatedAtUtc{get;set;}=DateTime.UtcNow;
 public DateTime UpdatedAtUtc{get;set;}=DateTime.UtcNow; public DateTime? SubmittedAtUtc{get;set;} public DateTime? ReviewedAtUtc{get;set;}
 [MaxLength(450)] public string? ReviewedByUserId{get;set;} [MaxLength(1000)] public string? ReviewComment{get;set;}
 public WarehouseLocation? WarehouseLocation{get;set;} public ICollection<InventoryRequestLine> Lines{get;set;}=new List<InventoryRequestLine>();
}
public sealed class InventoryRequestLine {
 public int CompanyId{get;set;} public int Id{get;set;} public int InventoryRequestId{get;set;} public int LineNumber{get;set;} public int InventoryItemId{get;set;}
 [Precision(18,6)] public decimal RequestedQuantity{get;set;} [Required,MaxLength(30)] public string Unit{get;set;}="";
 public InventoryRequest? InventoryRequest{get;set;} public InventoryItem? InventoryItem{get;set;} public ICollection<InventoryReservation> Reservations{get;set;}=new List<InventoryReservation>();
}
public sealed class InventoryReservation {
 public long Id{get;set;} public int CompanyId{get;set;} public int InventoryRequestId{get;set;} public int InventoryRequestLineId{get;set;} public int InventoryItemId{get;set;} public int WarehouseLocationId{get;set;}
 [Precision(18,6)] public decimal Quantity{get;set;} public InventoryReservationStatus Status{get;set;}=InventoryReservationStatus.Active;
 [Required,MaxLength(450)] public string CreatedByUserId{get;set;}=""; [MaxLength(450)] public string? ReleasedByUserId{get;set;}
 public DateTime ReservedAtUtc{get;set;}=DateTime.UtcNow; public DateTime? ReleasedAtUtc{get;set;} public DateTime? ConsumedAtUtc{get;set;}
 public InventoryRequest? InventoryRequest{get;set;} public InventoryRequestLine? InventoryRequestLine{get;set;} public InventoryItem? InventoryItem{get;set;} public WarehouseLocation? WarehouseLocation{get;set;}
}