import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { client } from "@skoruba/duende.identityserver.admin.api.client";
import ApiHelper from "@/helpers/ApiHelper";
import { queryKeys } from "./QueryKeys";
import {
  Organization,
  OrganizationInvitationCreated,
  OrganizationMember,
  OrganizationMembersData,
  OrganizationRole,
  OrganizationsData,
  Project,
  ProjectsData,
} from "@/models/Tenancy/TenancyModels";

const organizationsClient = () =>
  new client.OrganizationsClient(ApiHelper.getApiBaseUrl());

const projectsClient = () =>
  new client.ProjectsClient(ApiHelper.getApiBaseUrl());

const membersClient = () => new client.MembersClient(ApiHelper.getApiBaseUrl());

export const getOrganizations = async (
  searchTerms: string,
  pageIndex: number,
  pageSize: number,
): Promise<OrganizationsData> => {
  const result = await organizationsClient().get(
    searchTerms,
    pageIndex + 1,
    pageSize,
  );

  return {
    items: (result.organizations ?? []) as unknown as Organization[],
    totalCount: result.totalCount ?? 0,
  };
};

export const useOrganizations = (
  searchTerms: string,
  pageIndex: number,
  pageSize: number,
) =>
  useQuery({
    queryKey: [queryKeys.organizations, searchTerms, pageIndex, pageSize],
    queryFn: () => getOrganizations(searchTerms, pageIndex, pageSize),
  });

export const useOrganization = (organizationSlug?: string) =>
  useQuery({
    queryKey: [queryKeys.organization, organizationSlug],
    // Without a slug there is nothing to fetch; the route has not resolved yet.
    enabled: !!organizationSlug,
    queryFn: async () =>
      (await organizationsClient().get2(
        organizationSlug!,
      )) as unknown as Organization,
  });

export const useCreateOrganization = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (organization: {
      name: string;
      slug?: string;
      description?: string;
    }) =>
      (await organizationsClient().post({
        ...organization,
        isActive: true,
      } as never)) as unknown as Organization,
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: [queryKeys.organizations] }),
  });
};

export const useUpdateOrganization = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (organization: Organization) =>
      organizationsClient().put(organization as never),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: [queryKeys.organizations] });
      queryClient.invalidateQueries({ queryKey: [queryKeys.organization] });
    },
  });
};

export const useDeleteOrganization = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (id: string) => organizationsClient().delete(id),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: [queryKeys.organizations] }),
  });
};

export const useProjects = (
  organizationSlug: string | undefined,
  searchTerms: string,
  pageIndex: number,
  pageSize: number,
) =>
  useQuery({
    queryKey: [
      queryKeys.projects,
      organizationSlug,
      searchTerms,
      pageIndex,
      pageSize,
    ],
    enabled: !!organizationSlug,
    queryFn: async (): Promise<ProjectsData> => {
      const result = await projectsClient().get(
        searchTerms,
        pageIndex + 1,
        pageSize,
        organizationSlug!,
      );

      return {
        items: (result.projects ?? []) as unknown as Project[],
        totalCount: result.totalCount ?? 0,
      };
    },
  });

export const useCreateProject = (organizationSlug: string | undefined) => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (project: {
      name: string;
      slug?: string;
      description?: string;
      environment?: string;
    }) =>
      (await projectsClient().post(organizationSlug!, {
        ...project,
        isActive: true,
      } as never)) as unknown as Project,
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: [queryKeys.projects] }),
  });
};

export const useUpdateProject = (organizationSlug: string | undefined) => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (project: Project) =>
      projectsClient().put(organizationSlug!, project as never),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: [queryKeys.projects] }),
  });
};

export const useDeleteProject = (organizationSlug: string | undefined) => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (id: string) =>
      projectsClient().delete(id, organizationSlug!),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: [queryKeys.projects] }),
  });
};

export const useOrganizationMembers = (
  organizationSlug: string | undefined,
  pageIndex: number,
  pageSize: number,
) =>
  useQuery({
    queryKey: [
      queryKeys.organizationMembers,
      organizationSlug,
      pageIndex,
      pageSize,
    ],
    enabled: !!organizationSlug,
    queryFn: async (): Promise<OrganizationMembersData> => {
      const result = await membersClient().get(
        pageIndex + 1,
        pageSize,
        organizationSlug!,
      );

      return {
        items: (result.members ?? []) as unknown as OrganizationMember[],
        totalCount: result.totalCount ?? 0,
      };
    },
  });

export const useUpdateMemberRole = (organizationSlug: string | undefined) => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (payload: { userId: string; role: OrganizationRole }) =>
      membersClient().put(organizationSlug!, payload as never),
    onSuccess: () =>
      queryClient.invalidateQueries({
        queryKey: [queryKeys.organizationMembers],
      }),
  });
};

export const useRemoveMember = (organizationSlug: string | undefined) => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (targetUserId: string) =>
      membersClient().delete(targetUserId, organizationSlug!),
    onSuccess: () =>
      queryClient.invalidateQueries({
        queryKey: [queryKeys.organizationMembers],
      }),
  });
};

/**
 * Redeems an invitation token for the signed-in user.
 *
 * The organization list is invalidated on success because the user has just
 * gained access to one that was previously invisible to them.
 */
export const useAcceptInvitation = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (token: string) =>
      (await organizationsClient().acceptInvitation({
        token,
      } as never)) as unknown as Organization,
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: [queryKeys.organizations] }),
  });
};

export const useCreateInvitation = (organizationSlug: string | undefined) => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (invitation: { email: string; role: OrganizationRole }) =>
      (await membersClient().createInvitation(organizationSlug!, {
        ...invitation,
      } as never)) as unknown as OrganizationInvitationCreated,
    onSuccess: () =>
      queryClient.invalidateQueries({
        queryKey: [queryKeys.organizationMembers],
      }),
  });
};
