import axiosClient from './axiosClient';

export const attendanceApi = {
  checkIn: (eventId, registrationCode) =>
    axiosClient.post('/attendance/check-in', { eventId, registrationCode }).then((r) => r.data),
  getByEvent: (eventId) => axiosClient.get(/events/${eventId}/attendance).then((r) => r.data),
};