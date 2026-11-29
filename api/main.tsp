import "@typespec/http";
import "@typespec/openapi3";

using TypeSpec.Http;

@service(#{ title: "Calendar" })
namespace Calendar;

@minLength(1)
@pattern("\\S")
scalar RequiredText extends string;

model MeetingType {
  id: RequiredText;
  name: RequiredText;
  description: RequiredText;
  @minValue(1) durationMinutes: int32;
}

model ApiError<Code extends string> {
  code: Code;
  message: string;
}

@route("/api/meeting-types")
@post
op createMeetingType(@body request: MeetingType):
  | { @statusCode status: 201; @body result: MeetingType; }
  | { @statusCode status: 400; @body error: ApiError<"invalid_data">; }
  | { @statusCode status: 409; @body error: ApiError<"meeting_type_exists">; };

@route("/api/meeting-types")
@get
op listMeetingTypes(): MeetingType[];

model Slot {
  startsAt: offsetDateTime;
  endsAt: offsetDateTime;
}

model SlotWindow {
  timeZone: "Europe/Moscow";
  fromDate: plainDate;
  throughDate: plainDate;
  slots: Slot[];
}

@route("/api/meeting-types/{id}/slots")
@get
op listSlots(@path id: RequiredText):
  | { @statusCode status: 200; @body result: SlotWindow; }
  | { @statusCode status: 404; @body error: ApiError<"meeting_type_not_found">; };

model BookingRequest {
  meetingTypeId: RequiredText;
  startsAt: offsetDateTime;
  ...Record<never>;
}

model Booking {
  id: string;
  meetingTypeId: RequiredText;
  meetingTypeName: string;
  ...Slot;
}

@route("/api/bookings")
@post
op createBooking(@body request: BookingRequest):
  | { @statusCode status: 201; @body result: Booking; }
  | { @statusCode status: 400; @body error: ApiError<"invalid_data" | "invalid_start">; }
  | { @statusCode status: 404; @body error: ApiError<"meeting_type_not_found">; }
  | { @statusCode status: 409; @body error: ApiError<"slot_taken">; };
