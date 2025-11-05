import { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { eventsAPI, registrationsAPI } from '../services/api';
import { useAuth } from '../context/AuthContext';

const EventDetail = () => {
  const { id } = useParams();
  const navigate = useNavigate();
  const { user, isAttendee, isOrganizer, isAdmin } = useAuth();
  const [event, setEvent] = useState(null);
  const [loading, setLoading] = useState(true);
  const [registrations, setRegistrations] = useState([]);
  const [registering, setRegistering] = useState(false);

  useEffect(() => {
    fetchEvent();
    if (isOrganizer || isAdmin) {
      fetchRegistrations();
    }
  }, [id]);

  const fetchEvent = async () => {
    try {
      const response = await eventsAPI.getById(id);
      setEvent(response.data);
    } catch (error) {
      console.error('Failed to fetch event:', error);
    } finally {
      setLoading(false);
    }
  };

  const fetchRegistrations = async () => {
    try {
      const response = await registrationsAPI.getByEvent(id);
      setRegistrations(response.data);
    } catch (error) {
      console.error('Failed to fetch registrations:', error);
    }
  };

  const handleRegister = async () => {
    try {
      setRegistering(true);
      await registrationsAPI.register(event.id);
      await fetchEvent();
      alert('Registered successfully!');
    } catch (error) {
      alert(error.response?.data?.message || 'Registration failed');
    } finally {
      setRegistering(false);
    }
  };

  const handleUnregister = async () => {
    if (!window.confirm('Are you sure you want to unregister?')) return;

    try {
      await registrationsAPI.unregister(event.id);
      await fetchEvent();
      alert('Unregistered successfully!');
    } catch (error) {
      alert(error.response?.data?.message || 'Unregistration failed');
    }
  };

  const handleStatusChange = async (newStatus) => {
    try {
      await eventsAPI.update(id, { status: newStatus });
      await fetchEvent();
    } catch (error) {
      alert('Failed to update status');
    }
  };

  if (loading) {
    return <div className="text-center py-8">Loading...</div>;
  }

  if (!event) {
    return <div className="text-center py-8">Event not found</div>;
  }

  const canEdit = (isOrganizer && event.organizerId === user?.id) || isAdmin;
  const isPast = new Date(event.eventDateTime) < new Date();
  const registrationClosed = new Date(event.registrationDeadline) < new Date();

  return (
    <div>
      <button
        onClick={() => navigate(-1)}
        className="mb-4 text-blue-600 hover:text-blue-800"
      >
        ← Back
      </button>

      <div className="bg-white rounded-lg shadow-lg overflow-hidden">
        <div className="w-full aspect-[16/9] bg-gray-100 relative">
          {event.bannerUrl ? (
            <img
              src={event.bannerUrl}
              alt={event.title}
              className="absolute inset-0 w-full h-full object-cover object-center"
            />
          ) : (
            <div className="absolute inset-0 flex items-center justify-center text-gray-400">
              <span className="text-sm">No image</span>
            </div>
          )}
        </div>

        <div className="p-6">
          <div className="flex justify-between items-start mb-4">
            <div>
              <h1 className="text-3xl font-bold text-gray-900 mb-2">{event.title}</h1>
              <span
                className={`px-3 py-1 rounded text-sm font-semibold ${
                  event.status === 'Approved' || event.status === 'Upcoming'
                    ? 'bg-green-100 text-green-800'
                    : event.status === 'Ongoing'
                    ? 'bg-blue-100 text-blue-800'
                    : 'bg-gray-100 text-gray-800'
                }`}
              >
                {event.status}
              </span>
            </div>
            {canEdit && (
              <div className="flex space-x-2">
                <button
                  onClick={() => navigate(`/edit-event/${id}`)}
                  className="px-4 py-2 bg-blue-600 text-white rounded hover:bg-blue-700"
                >
                  Edit
                </button>
                {isAdmin && event.status === 'Pending' && (
                  <>
                    <button
                      onClick={() => {
                        eventsAPI.approve(id).then(() => fetchEvent());
                      }}
                      className="px-4 py-2 bg-green-600 text-white rounded hover:bg-green-700"
                    >
                      Approve
                    </button>
                    <button
                      onClick={() => {
                        eventsAPI.reject(id).then(() => fetchEvent());
                      }}
                      className="px-4 py-2 bg-red-600 text-white rounded hover:bg-red-700"
                    >
                      Reject
                    </button>
                  </>
                )}
              </div>
            )}
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-4 mb-6">
            <div>
              <p className="text-sm text-gray-500">Date & Time</p>
              <p className="font-semibold">{new Date(event.eventDateTime).toLocaleString()}</p>
            </div>
            <div>
              <p className="text-sm text-gray-500">Venue</p>
              <p className="font-semibold">{event.venue}</p>
            </div>
            <div>
              <p className="text-sm text-gray-500">Category</p>
              <p className="font-semibold">{event.category}</p>
            </div>
            <div>
              <p className="text-sm text-gray-500">Department</p>
              <p className="font-semibold">{event.department}</p>
            </div>
            <div>
              <p className="text-sm text-gray-500">Organizer</p>
              <p className="font-semibold">{event.organizerName}</p>
            </div>
            <div>
              <p className="text-sm text-gray-500">Registrations</p>
              <p className="font-semibold">
                {event.registrationCount}
                {event.participantLimit && ` / ${event.participantLimit}`}
              </p>
            </div>
          </div>

          <div className="mb-6">
            <h2 className="text-xl font-semibold mb-2">Description</h2>
            <p className="text-gray-700 whitespace-pre-wrap">{event.description}</p>
          </div>

          {event.rules && (
            <div className="mb-6">
              <h2 className="text-xl font-semibold mb-2">Rules</h2>
              <p className="text-gray-700 whitespace-pre-wrap">{event.rules}</p>
            </div>
          )}

          {isAttendee && (
            <div className="border-t pt-4">
              {event.isRegistered ? (
                <button
                  onClick={handleUnregister}
                  className="px-6 py-2 bg-red-600 text-white rounded hover:bg-red-700"
                >
                  Unregister
                </button>
              ) : (
                <button
                  onClick={handleRegister}
                  disabled={registering || registrationClosed || event.status !== 'Approved' && event.status !== 'Upcoming'}
                  className="px-6 py-2 bg-blue-600 text-white rounded hover:bg-blue-700 disabled:opacity-50"
                >
                  {registering
                    ? 'Registering...'
                    : registrationClosed
                    ? 'Registration Closed'
                    : event.status !== 'Approved' && event.status !== 'Upcoming'
                    ? 'Event Not Available'
                    : 'Register for Event'}
                </button>
              )}
            </div>
          )}

          {(isOrganizer || isAdmin) && (
            <div className="border-t pt-6 mt-6">
              <h2 className="text-xl font-semibold mb-4">Registered Participants</h2>
              {registrations.length === 0 ? (
                <p className="text-gray-500">No registrations yet</p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="min-w-full divide-y divide-gray-200">
                    <thead className="bg-gray-50">
                      <tr>
                        <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                          Name
                        </th>
                        <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                          Email
                        </th>
                        <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                          Status
                        </th>
                        <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                          Actions
                        </th>
                      </tr>
                    </thead>
                    <tbody className="bg-white divide-y divide-gray-200">
                      {registrations.map((reg) => (
                        <tr key={reg.id}>
                          <td className="px-6 py-4 whitespace-nowrap text-sm font-medium text-gray-900">
                            {reg.userName}
                          </td>
                          <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-500">
                            {reg.userEmail}
                          </td>
                          <td className="px-6 py-4 whitespace-nowrap">
                            <span
                              className={`px-2 py-1 text-xs rounded ${
                                reg.status === 'Approved' || reg.status === 'Attended'
                                  ? 'bg-green-100 text-green-800'
                                  : reg.status === 'Pending'
                                  ? 'bg-yellow-100 text-yellow-800'
                                  : 'bg-red-100 text-red-800'
                              }`}
                            >
                              {reg.status}
                            </span>
                          </td>
                          <td className="px-6 py-4 whitespace-nowrap text-sm space-x-2">
                            {reg.status === 'Pending' && (
                              <>
                                <button
                                  onClick={() => {
                                    registrationsAPI.approve(reg.id).then(() => fetchRegistrations());
                                  }}
                                  className="text-green-600 hover:text-green-800"
                                >
                                  Approve
                                </button>
                                <button
                                  onClick={() => {
                                    registrationsAPI.reject(reg.id).then(() => fetchRegistrations());
                                  }}
                                  className="text-red-600 hover:text-red-800"
                                >
                                  Reject
                                </button>
                              </>
                            )}
                            {reg.status === 'Approved' && !reg.checkedInAt && !isPast && (
                              <button
                                onClick={() => {
                                  registrationsAPI.checkIn(reg.id).then(() => fetchRegistrations());
                                }}
                                className="text-blue-600 hover:text-blue-800"
                              >
                                Check In
                              </button>
                            )}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
};

export default EventDetail;

